using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MonitoringTool.Core;
namespace MonitoringTool.App;
public partial class MainWindow : Window
{
 private sealed record TabEntry(string Name,string Icon,string Group,string GroupColor);
 private readonly List<TabEntry> _tabs = new()
 {
  new("SR Overview","▦","SR Operations","#17568B"),
  new("SR Trend","⌁","SR Operations","#17568B"),
  new("SR Details","▤","SR Operations","#17568B"),
  new("Action Counts","▥","Actions","#8B5D14")
 };
 private readonly Dictionary<string,bool> _groupExpanded = new(){{"SR Operations",true},{"Actions",true}};
 private readonly List<MonitoringRow> _rows = new();
 private string _tab = "SR Overview";
 private string _layout = "Compact";
 private bool _dark = true, _expanded, _activeOnly;
 private int _themeIndex = 0;
 private double _savedWidth = 220;
 private double _savedSplitRightWidth = 340;
 private readonly ConfigurationStore _configurationStore = new(
  System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
   "MonitoringTool","settings.json"));
 private bool _configurationLoaded;
 public MainWindow()
 {
  InitializeComponent();
  ApplyTheme();RenderTabs();LoadTab("SR Overview");ApplyLayout();
  try
  {
   var saved=_configurationStore.Load();
   if(saved.Tabs.Count==0){EnsureDefaultTabs(saved);_configurationStore.Apply(saved);}
   ApplyConfiguration(saved);
   _configurationLoaded=true;
  }
  catch(Exception ex)
  {
   MessageBox.Show("Saved settings could not be loaded. Existing file was NOT overwritten.\n"+ex.Message,
    "MonitoringTool settings",MessageBoxButton.OK,MessageBoxImage.Warning);
  }
 }
 private static void EnsureDefaultTabs(MonitoringConfiguration config)
 {
  if(config.Tabs.Count>0)return;
  config.Tabs.AddRange(new[]
  {
   new TabConfiguration{Id="sr-overview",Title="SR Overview",Group="SR Operations",AlarmEnabled=true},
   new TabConfiguration{Id="sr-trend",Title="SR Trend",Group="SR Operations"},
   new TabConfiguration{Id="sr-details",Title="SR Details",Group="SR Operations"},
   new TabConfiguration{Id="action-counts",Title="Action Counts",Group="Actions",AlarmEnabled=true}
  });
 }
 private void ApplyConfiguration(MonitoringConfiguration config)
 {
  int index=config.Theme switch {"Dark"=>0,"Soft Gray"=>1,"Warm Sand"=>2,"Light"=>3,"Graphite"=>4,"Ocean"=>5,"Sandstone"=>6,_=>0};
  _themeIndex=index;ApplyTheme();SetLayout(config.Layout);
 }
 private void OpenSection(string section,string? selectedTab=null)
 {
  if(!_configurationLoaded)
  {MessageBox.Show("Resolve the saved configuration error before editing.");return;}
  if(section=="Tab settings")
  {new QueriesWindow(_configurationStore,selectedTab){Owner=this}.ShowDialog();return;}
  if(section=="Queries")
  {new QueriesWindow(_configurationStore){Owner=this}.ShowDialog();return;}
  if(section=="Connections")
  {new ConnectionsWindow(_configurationStore){Owner=this}.ShowDialog();return;}
  var editor=new SettingsWindow(_configurationStore,ApplyConfiguration,section,selectedTab){Owner=this};
  editor.ShowDialog();
 }
 private void Settings_Click(object sender,RoutedEventArgs e)=>OpenSection("Appearance");
 private void Connections_Click(object sender,RoutedEventArgs e)=>OpenSection("Connections");
 private void Queries_Click(object sender,RoutedEventArgs e)=>OpenSection("Queries");
 private void Help_Click(object sender,RoutedEventArgs e)=>OpenSection("Help");
 protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
 {
  if(_configurationLoaded)
  {
   try
   {
    var saved=_configurationStore.CreateDraft();EnsureDefaultTabs(saved);
    saved.Theme=new[]{"Dark","Soft Gray","Warm Sand","Light","Graphite","Ocean","Sandstone"}[_themeIndex];
    saved.Layout=_layout;
    _configurationStore.Apply(saved);
   }
   catch(Exception ex)
   {
    var result=MessageBox.Show("Could not save settings: "+ex.Message+"\nClose without saving?",
     "MonitoringTool",MessageBoxButton.YesNo,MessageBoxImage.Warning);
    if(result!=MessageBoxResult.Yes)e.Cancel=true;
   }
  }
  base.OnClosing(e);
 }
 private void LoadTab(string name)
 {
  _tab=name; _rows.Clear();
  if(name=="Action Counts") _rows.AddRange(new[]{new MonitoringRow("Open",42,50,"NORMAL","10:35"),new MonitoringRow("Close",18,20,"NORMAL","10:35"),new MonitoringRow("Retry",9,5,"ALARM","10:35"),new MonitoringRow("Cleanup",6,10,"NORMAL","10:35")});
  else if(name=="SR Trend") _rows.AddRange(new[]{new MonitoringRow("08:00 SR Volume",12,10,"ALARM","08:00"),new MonitoringRow("09:00 SR Volume",16,10,"ALARM","09:00"),new MonitoringRow("10:00 SR Volume",21,10,"ALARM","10:00"),new MonitoringRow("10:35 SR Volume",25,10,"ALARM","10:35")});
  else if(name=="SR Details") _rows.AddRange(new[]{new MonitoringRow("SR-10001 · Remove Barring",1,0,"NORMAL","10:31"),new MonitoringRow("SR-10002 · Queue Inquiry",1,0,"NORMAL","10:32"),new MonitoringRow("SR-10003 · Service Update",1,0,"NORMAL","10:34")});
  else _rows.AddRange(new[]{new MonitoringRow("SR Volume",25,10,"ALARM","10:35"),new MonitoringRow("Pending Orders",4,10,"NORMAL","10:34"),new MonitoringRow("Queue Errors",2,5,"NORMAL","10:34"),new MonitoringRow("Reader Latency",178,500,"NORMAL","10:33"),new MonitoringRow("Queue Backlog",8,15,"NORMAL","10:32"),new MonitoringRow("Data Freshness",18,15,"STALE","10:30"),new MonitoringRow("Action Count",6,10,"NORMAL","10:29")});
  PageTitle.Text=_layout=="Focus"?"Active alarms":name;
  AlarmCount.Text=_rows.Count(x=>x.State=="ALARM").ToString();
  var first=_rows.FirstOrDefault(x=>x.State=="ALARM");
  FocusLabel.Text=first is null?"NO ACTIVE ALARMS IN SAMPLE":$"ACTIVE ALARM · {first.Metric}";
  FocusValue.Text=first is null?"0":first.Value.ToString(); FocusThreshold.Text=first is null?"—":first.Threshold.ToString();
  FilterRows();
  RenderTabs();
 }
 private void FilterRows(){if(RowsView==null)return;var q=SearchBox?.Text?.Trim()??"";RowsView.ItemsSource=_rows.Where(x=>(!_activeOnly||x.State=="ALARM")&&(q.Length==0||x.Metric.Contains(q,StringComparison.OrdinalIgnoreCase)||x.State.Contains(q,StringComparison.OrdinalIgnoreCase))).ToArray();}
 private void Tab_Click(object sender,RoutedEventArgs e){if(sender is Button b&&b.Tag is string name)LoadTab(name);}
 private void Search_TextChanged(object sender,TextChangedEventArgs e){if(SearchHint!=null)SearchHint.Visibility=string.IsNullOrEmpty(SearchBox.Text)?Visibility.Visible:Visibility.Collapsed;FilterRows();}
 private void Active_Click(object sender,RoutedEventArgs e){_activeOnly=!_activeOnly;ActiveButton.Content=_activeOnly?"Show all":"Active only";FilterRows();}
 private void Row_Click(object sender,MouseButtonEventArgs e){if(sender is FrameworkElement fe&&fe.DataContext is MonitoringRow row){RightTitle.Text=row.Metric;RightContent.Text=$"Value: {row.Value}   Threshold: {row.Threshold}   State: {row.State}   Updated: {row.Updated}";if(_layout!="Detailed")SetLayout("Detailed");}}
 private void LayoutButton_Click(object sender,RoutedEventArgs e){LayoutPopup.IsOpen=!LayoutPopup.IsOpen;}
 private void LayoutChoice_Click(object sender,RoutedEventArgs e){if(sender is Button b&&b.Tag is string name){SetLayout(name);LayoutPopup.IsOpen=false;}}
 private void SetLayout(string name)
 {
  if(_layout=="Split" && name!="Split" && RightColumn.ActualWidth>=240)
   _savedSplitRightWidth=RightColumn.ActualWidth;
  _layout=name;
  LayoutButton.Content=$"\u25a6  {name}  \u25be";
  ApplyLayout();
 }
 private void ApplyLayout()
 {
  bool focus=_layout=="Focus",detail=_layout=="Detailed",split=_layout=="Split";
  Kpis.Visibility=focus?Visibility.Collapsed:Visibility.Visible;
  FocusCard.Visibility=focus?Visibility.Visible:Visibility.Collapsed;
  BottomChart.Visibility=(detail||_layout=="Compact"||_tab=="SR Trend")?Visibility.Visible:Visibility.Collapsed;
  RightPanel.Visibility=(detail||split)?Visibility.Visible:Visibility.Collapsed;
  ContentSplitter.Visibility=(detail||split)?Visibility.Visible:Visibility.Collapsed;
  DividerColumn.Width=(detail||split)?new GridLength(6):new GridLength(0);
  // A GridSplitter can convert star widths into pixels. Always normalize the
  // left column before re-entering Split so a nearly-zero right pane cannot persist.
  LeftContentColumn.Width=new GridLength(1,GridUnitType.Star);
  if(split)
  {
   double available=ContentGrid.ActualWidth>650?ContentGrid.ActualWidth:1000;
   double maxRight=Math.Max(240,available-360);
   double right=Math.Clamp(_savedSplitRightWidth,240,maxRight);
   RightColumn.MinWidth=240;
   RightColumn.Width=new GridLength(right,GridUnitType.Pixel);
  }
  else if(detail)
  {
   RightColumn.MinWidth=240;
   RightColumn.Width=new GridLength(.65,GridUnitType.Star);
  }
  else
  {
   RightColumn.MinWidth=0;
   RightColumn.Width=new GridLength(0);
  }
  PageTitle.Text=focus?"Active alarms":_tab;
  // Detailed view must not change the user-selected sidebar expansion state.
 }
 private void ToggleSidebar_Click(object sender,RoutedEventArgs e)=>ToggleSidebar();
 private void ToggleSidebar()
 {
  if(_expanded)
  {
   _savedWidth=SidebarWidth.ActualWidth>100?SidebarWidth.ActualWidth:_savedWidth;
   SidebarWidth.Width=new GridLength(0);
   CompactWidth.Width=new GridLength(48);
   ExpandedTabs.Visibility=Visibility.Collapsed;
   CompactTabItems.Visibility=Visibility.Visible;
   CompactAdd.Visibility=Visibility.Visible;
   SidebarSplitter.Visibility=Visibility.Collapsed;
   _expanded=false;
  }
  else
  {
   CompactWidth.Width=new GridLength(0);
   SidebarWidth.Width=new GridLength(_savedWidth);
   ExpandedTabs.Visibility=Visibility.Visible;
   CompactTabItems.Visibility=Visibility.Collapsed;
   CompactAdd.Visibility=Visibility.Collapsed;
   SidebarSplitter.Visibility=Visibility.Visible;
   _expanded=true;
  }
 }
 private void Window_PreviewKeyDown(object sender,KeyEventArgs e){if(Keyboard.Modifiers!=(ModifierKeys.Control|ModifierKeys.Shift))return;if(e.Key==Key.B)ToggleSidebar();else if(e.Key==Key.Left||e.Key==Key.Right){if(!_expanded)ToggleSidebar();_savedWidth=Math.Clamp(SidebarWidth.ActualWidth+(e.Key==Key.Left?-24:24),160,450);SidebarWidth.Width=new GridLength(_savedWidth);}else if(e.Key==Key.D0||e.Key==Key.NumPad0){_savedWidth=220;if(!_expanded)ToggleSidebar();SidebarWidth.Width=new GridLength(220);}else return;e.Handled=true;}
 private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
 // A border-based button template prevents the native Windows button chrome
 // from overriding selected/hover backgrounds in either theme.
 private static Style EdgeButtonStyle()
 {
  var style=new Style(typeof(Button));
  var template=new ControlTemplate(typeof(Button));
  var border=new FrameworkElementFactory(typeof(Border));
  border.Name="Pill";
  border.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background") { RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
  border.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));
  var content=new FrameworkElementFactory(typeof(ContentPresenter));
  content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
  content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Stretch);
  content.SetValue(ContentPresenter.MarginProperty,new Thickness(9,0,9,0));
  border.AppendChild(content);
  template.VisualTree=border;
  style.Setters.Add(new Setter(Button.TemplateProperty,template));
  style.Setters.Add(new Setter(Button.FocusVisualStyleProperty,null));
  return style;
 }
 private Button MakeTabButton(TabEntry tab,bool compact)
 {
  bool selected=tab.Name==_tab;
  var foreground=(Brush)FindResource("TextBrush");
  var icon=new TextBlock { Text=tab.Icon,FontSize=15,Width=compact?20:24,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=foreground };
  var row=new StackPanel { Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center };
  row.Children.Add(icon);
  if(!compact)
  {
   row.Children.Add(new TextBlock { Text=tab.Name,FontSize=13,VerticalAlignment=VerticalAlignment.Center,Foreground=foreground,TextTrimming=TextTrimming.CharacterEllipsis });
   if(tab.Name=="SR Overview")row.Children.Add(new TextBlock { Text="  \uD83D\uDD14",FontFamily=new FontFamily("Segoe UI Emoji"),FontSize=13,Foreground=Brush("#F36A7B"),VerticalAlignment=VerticalAlignment.Center,ToolTip="Sample alarm indicator (UI preview only)" });
  }
  var button=new Button
  {
   Content=row,Tag=tab.Name,ToolTip=tab.Name,
   Height=compact?37:34,Margin=compact?new Thickness(5,2,5,2):new Thickness(0,1,5,1),
   Background=selected?Brush(_dark?"#45474C":"#E1E5EB"):Brush("#00000000"),
   BorderThickness=new Thickness(0),Cursor=Cursors.Hand,
   HorizontalContentAlignment=HorizontalAlignment.Stretch,
   Style=EdgeButtonStyle()
  };
  button.MouseEnter+=(_,_)=>{if(!selected)button.Background=Brush(_dark?"#343740":"#E9EDF2");};
  button.MouseLeave+=(_,_)=>{if(!selected)button.Background=Brush("#00000000");};
  button.Click+=Tab_Click;
  return button;
 }
 private void RenderTabs()
 {
  if(CompactTabItems==null||ExpandedTabItems==null)return;
  CompactTabItems.Children.Clear();ExpandedTabItems.Children.Clear();
  foreach(var group in _tabs.Select(t=>t.Group).Distinct())
  {
   var tabs=_tabs.Where(t=>t.Group==group).ToList();
   var accent=Brush(_themeIndex switch {4=>group=="SR Operations"?"#467EB4":"#8974A9",5=>group=="SR Operations"?"#16A9B4":"#428ED0",6=>group=="SR Operations"?"#BC6D43":"#84946A",_=>tabs[0].GroupColor});
   var groupHeader=new Button
   {
    Content=new TextBlock {Text=(_groupExpanded[group]?"\u25be  ":"\u25b8  ")+group,Foreground=Brush("#FFFFFF"),FontSize=12,VerticalAlignment=VerticalAlignment.Center},
    Height=29,Margin=new Thickness(4,9,7,4),Padding=new Thickness(9,0,5,0),
    Background=accent,BorderThickness=new Thickness(0),Cursor=Cursors.Hand,
    HorizontalContentAlignment=HorizontalAlignment.Stretch,Style=EdgeButtonStyle()
   };
   groupHeader.Click+=(_,_)=>{_groupExpanded[group]=!_groupExpanded[group];RenderTabs();};
   ExpandedTabItems.Children.Add(groupHeader);
   // Collapsed view uses the SAME group and tab order, with a short color indicator.
   var compactGroup=new Button {Height=18,Margin=new Thickness(5,5,5,1),Background=Brush("#00000000"),BorderThickness=new Thickness(0),ToolTip=group,Cursor=Cursors.Hand,Style=EdgeButtonStyle()};
   compactGroup.Content=new Border {Width=24,Height=3,CornerRadius=new CornerRadius(2),Background=accent,HorizontalAlignment=HorizontalAlignment.Center};
   compactGroup.Click+=(_,_)=>{_groupExpanded[group]=!_groupExpanded[group];RenderTabs();};
   CompactTabItems.Children.Add(compactGroup);
   if(!_groupExpanded[group])continue;
   var nested=new StackPanel {Margin=new Thickness(11,0,0,3)};
   var groupBody=new Border {BorderBrush=accent,BorderThickness=new Thickness(2,0,0,0),Margin=new Thickness(10,0,0,0),Child=nested};
   ExpandedTabItems.Children.Add(groupBody);
   foreach(var tab in tabs)
   {
    nested.Children.Add(MakeTabButton(tab,false));
    CompactTabItems.Children.Add(MakeTabButton(tab,true));
   }
  }
 }
 private void Theme_Click(object sender,RoutedEventArgs e) => ThemePopup.IsOpen=!ThemePopup.IsOpen;
 private void ThemeChoice_Click(object sender,RoutedEventArgs e)
 {
  if(sender is Button b && int.TryParse(b.Tag?.ToString(),out int index) && index>=0 && index<7)
  {
   _themeIndex=index;ApplyTheme();ThemePopup.IsOpen=false;
   // Persist immediately so Appearance, Connections and Designer read the same profile.
   if(_configurationLoaded)
   {
    try { var config=_configurationStore.CreateDraft();config.Theme=new[]{"Dark","Soft Gray","Warm Sand","Light","Graphite","Ocean","Sandstone"}[index];_configurationStore.Apply(config); }
    catch(Exception ex) { MessageBox.Show("Theme was applied but could not be saved: "+ex.Message,"MonitoringTool",MessageBoxButton.OK,MessageBoxImage.Warning); }
   }
  }
 }
 private void ApplyTheme()
 {
  // Dark, Soft Gray, Warm Sand, Light. Keep the dark flag for tab hover/selection contrast.
  var palettes=new (string Name,string Canvas,string Surface,string Text,string Muted,string Header,string Input,string Border)[]
  {
   ("Dark","#17191F","#22252E","#F5F5F7","#B6BECC","#422B36","#30343F","#3D424E"),
   ("Soft Gray","#DCE2E8","#EDF0F3","#202A35","#4B5A69","#684050","#D3DAE2","#B4BEC9"),
   ("Warm Sand","#E7E1D6","#F2EDE4","#302C2B","#605951","#684050","#DED5C7","#C7BAA8"),
   ("Light","#F2F4F7","#FFFFFF","#202631","#485568","#684050","#EDF0F5","#D0D6DF"),
   ("Graphite","#DCE3EA","#F1F4F8","#1B2C40","#516276","#425E7B","#D5DEE9","#B3C0D0"),
   ("Ocean","#10283A","#1B394E","#F2FAFC","#BCD7E3","#12637B","#264C63","#37637A"),
   ("Sandstone","#E9E1D5","#F7F0E7","#352B2A","#6B5952","#785743","#E5D8C8","#C7B6A4")
  };
  var theme=palettes[_themeIndex];
  _dark=_themeIndex==0||_themeIndex==5;
  Set("CanvasBrush",theme.Canvas);Set("SurfaceBrush",theme.Surface);
  Set("TextBrush",theme.Text);Set("MutedBrush",theme.Muted);
  Set("HeaderBrush",theme.Header);Set("InputBrush",theme.Input);
  Set("BorderBrushTheme",theme.Border);
  Set("HoverBrush",_themeIndex switch {0=>"#343740",1=>"#CBD4DE",2=>"#D8CDBD",4=>"#C6D6E7",5=>"#31556C",6=>"#E2D1BD",_=>"#E2E7ED"});
  Set("PressedBrush",_themeIndex switch {0=>"#45474C",1=>"#BAC6D2",2=>"#CBBBA5",4=>"#B6C9DE",5=>"#3A657F",6=>"#D4BFA8",_=>"#D1D9E3"});
  ThemeButton.Content="\u263C  "+theme.Name+"  \u25be";
  DarkCheck.Visibility=_themeIndex==0?Visibility.Visible:Visibility.Collapsed;
  GrayCheck.Visibility=_themeIndex==1?Visibility.Visible:Visibility.Collapsed;
  SandCheck.Visibility=_themeIndex==2?Visibility.Visible:Visibility.Collapsed;
  LightCheck.Visibility=_themeIndex==3?Visibility.Visible:Visibility.Collapsed;
  GraphiteCheck.Visibility=_themeIndex==4?Visibility.Visible:Visibility.Collapsed;
  OceanCheck.Visibility=_themeIndex==5?Visibility.Visible:Visibility.Collapsed;
  StoneCheck.Visibility=_themeIndex==6?Visibility.Visible:Visibility.Collapsed;
  Set("ChartSeries1",_themeIndex switch {1=>"#547EA8",2=>"#C4874C",3=>"#527EB1",4=>"#437FD0",5=>"#28B9B5",6=>"#D99B38",_=>"#B84B6B"});
  Set("ChartSeries2",_themeIndex switch {1=>"#7698B7",2=>"#9F9362",3=>"#6AA7A3",4=>"#7793C4",5=>"#399AD1",6=>"#BF6449",_=>"#B84B6B"});
  Set("ChartSeries3",_themeIndex switch {1=>"#9C88B9",2=>"#B66F72",3=>"#947DB7",4=>"#8C78AE",5=>"#6D8DDA",6=>"#8C9E76",_=>"#B84B6B"});
  RenderTabs();
 }
 private void Set(string key,string color)=>Resources[key]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
 private void TabSettings_Click(object sender,RoutedEventArgs e)=>OpenSection("Tab settings",_tab);
 private void CloseTabSettings_Click(object sender,RoutedEventArgs e)=>TabSettingsPopup.IsOpen=false;
 private void Placeholder_Click(object sender,RoutedEventArgs e)=>MessageBox.Show("This control belongs to a later approved phase. No database operation was performed.","UI preview",MessageBoxButton.OK,MessageBoxImage.Information);
}
