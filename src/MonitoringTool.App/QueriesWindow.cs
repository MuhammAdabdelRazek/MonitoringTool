using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MonitoringTool.Core;

namespace MonitoringTool.App;

// Phase 3 configuration editor only: SQL is never executed or previewed here.
internal sealed class QueriesWindow : Window
{
 readonly ConfigurationStore store;
 readonly MonitoringConfiguration draft;
 readonly ListBox queries = new(); // one row per monitoring tab
 readonly ComboBox tabs = new(), connection = new(), visual = new();
 readonly TextBox title = new(), sql = new(), x = new(), y = new(), interval = new(), alarmColumn = new(), threshold = new(), sound = new();
 readonly DataGrid columnGrid = new(){AutoGenerateColumns=false,CanUserAddRows=true,CanUserDeleteRows=true,HeadersVisibility=DataGridHeadersVisibility.Column,MinHeight=155,Height=175};
 System.Collections.ObjectModel.ObservableCollection<ColumnEdit> columnRows = new();
 public sealed class ColumnEdit { public string Source {get;set;}=""; public string Type {get;set;}="Text"; public string Label {get;set;}=""; }
 readonly CheckBox alarm = new(){Content="Enable alarm for this tab"};
 readonly TextBlock message = new(){TextWrapping=TextWrapping.Wrap,Foreground=Brushes.LightBlue,Margin=new Thickness(12)};
 QueryDefinition? current;
 bool loading;
 static SolidColorBrush B(string hex)=>new((Color)ColorConverter.ConvertFromString(hex));
 public QueriesWindow(ConfigurationStore configurationStore,string? selectedTab=null)
 {
  ConfigurationTheme.Apply(this, configurationStore.Load().Theme);
  store=configurationStore;draft=store.CreateDraft();Title="MonitoringTool | Monitoring Designer";Width=1100;Height=790;MinWidth=900;MinHeight=600;
  WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=B("#20232B");Foreground=Brushes.White;
  var root=new DockPanel{Margin=new Thickness(18)};Content=root;
  var heading=new TextBlock{Text="Monitoring Designer",FontSize=23,Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(heading,Dock.Top);root.Children.Add(heading);
  var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
  footer.Children.Add(Btn("Save configuration",(_,_)=>Save()));footer.Children.Add(Btn("Close",(_,_)=>Close()));
  DockPanel.SetDock(message,Dock.Bottom);root.Children.Add(message);
  var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(260)});grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});root.Children.Add(grid);
  var left=new DockPanel{Background=B("#252A34"),Margin=new Thickness(0,0,14,0)};grid.Children.Add(left);
  var leftButtons=new WrapPanel{Margin=new Thickness(8)};DockPanel.SetDock(leftButtons,Dock.Bottom);left.Children.Add(leftButtons);
  leftButtons.Children.Add(new TextBlock{Text="Select a tab to edit its own query",Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(5)});
  queries.SelectionChanged+=(_,_)=>SelectQuery();queries.Background=B("#252A34");queries.Foreground=Brushes.White;queries.BorderThickness=new Thickness(0);left.Children.Add(queries);
  var panel=new StackPanel{Margin=new Thickness(18)};var editorScroll=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=B("#252A34")};Grid.SetColumn(editorScroll,1);grid.Children.Add(editorScroll);
  Field(panel,"Query name",title);
  Field(panel,"SQL text (stored only; never executed in Phase 3)",sql);sql.AcceptsReturn=true;sql.TextWrapping=TextWrapping.NoWrap;sql.Height=125;sql.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  panel.Children.Add(new TextBlock{Text="Result columns",FontSize=17,Margin=new Thickness(0,16,0,5)});
  panel.Children.Add(new TextBlock{Text="Add a row for each column returned by SQL. Enter its name, choose the type and optionally rename its label.",Foreground=B("#BDCCDD"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)});
  columnGrid.Columns.Add(new DataGridTextColumn{Header="SQL column",Binding=new System.Windows.Data.Binding("Source"),Width=new DataGridLength(2,DataGridLengthUnitType.Star)});
  columnGrid.Columns.Add(new DataGridComboBoxColumn{Header="Type",SelectedItemBinding=new System.Windows.Data.Binding("Type"),ItemsSource=new[]{"Text","Number","DateTime","Boolean"},Width=new DataGridLength(130)});
  columnGrid.Columns.Add(new DataGridTextColumn{Header="Display label",Binding=new System.Windows.Data.Binding("Label"),Width=new DataGridLength(2,DataGridLengthUnitType.Star)});
  columnGrid.ItemsSource=columnRows;columnGrid.Background=B("#303846");columnGrid.Foreground=Brushes.White;columnGrid.RowBackground=B("#303846");columnGrid.AlternatingRowBackground=B("#384254");
  panel.Children.Add(columnGrid);
  panel.Children.Add(Btn("+ Add column",(_,_)=>columnRows.Add(new ColumnEdit())));
  var tabPanel=new StackPanel{Margin=new Thickness(12,6,12,12)};
  panel.Children.Add(new Expander{Header="Tab setup  |  Connection, display, schedule & alerts",IsExpanded=true,Content=tabPanel,Margin=new Thickness(0,16,0,8),FontSize=15});
  
  // The selected tab on the left owns exactly one query and one mapping.
  Field(tabPanel,"Connection used by this tab",connection);
  Field(tabPanel,"Display",visual);foreach(var kind in new[]{"Table","Line","Bar","Both"})visual.Items.Add(kind);
  Field(tabPanel,"Chart X column (if chart)",x);Field(tabPanel,"Chart Y numeric column (if chart)",y);
  Field(tabPanel,"Refresh interval (seconds)",interval);
  tabPanel.Children.Add(alarm);alarm.Margin=new Thickness(0,12,0,4);alarm.Checked+=(_,_)=>AlarmVisibility();alarm.Unchecked+=(_,_)=>AlarmVisibility();
  var alarmPanel=new StackPanel();tabPanel.Children.Add(alarmPanel);
  Field(alarmPanel,"Alarm column (numeric rule preview)",alarmColumn);Field(alarmPanel,"Threshold",threshold);Field(alarmPanel,"Sound name (playback later)",sound);
  alarm.Tag=alarmPanel;

  connection.Items.Add("(None)");foreach(var c in draft.Connections)connection.Items.Add(c.Id);
  RefreshQueries(selectedTab);
  message.Text="Choose a monitoring tab on the left. Each tab has one independent SQL query and mapping. Save before switching tabs.";
 }
 static Button Btn(string text,RoutedEventHandler click)
 {var b=new Button{Content=text,Margin=new Thickness(5),Padding=new Thickness(12,7,12,7),Background=B("#394357"),Foreground=Brushes.White,BorderThickness=new Thickness(0)};b.Click+=click;return b;}
 static void Field(Panel panel,string label,Control input)
 {panel.Children.Add(new TextBlock{Text=label,Foreground=B("#CED9E9"),Margin=new Thickness(0,9,0,4),TextWrapping=TextWrapping.Wrap});input.Margin=new Thickness(0,0,0,3);input.MinHeight=30;input.Background=B("#323947");input.Foreground=Brushes.White;panel.Children.Add(input);}
 void AlarmVisibility(){if(alarm.Tag is UIElement p)p.Visibility=alarm.IsChecked==true?Visibility.Visible:Visibility.Collapsed;}
 void RefreshQueries(string? tabTitle)
 {
  loading=true;queries.Items.Clear();
  foreach(var tab in draft.Tabs)queries.Items.Add(new ListBoxItem{Content=tab.Title,Tag=tab.Id,Padding=new Thickness(9)});
  queries.SelectedItem=queries.Items.OfType<ListBoxItem>().FirstOrDefault(i=>draft.Tabs.Any(t=>t.Id==(string)i.Tag&&t.Title==tabTitle))??queries.Items.OfType<ListBoxItem>().FirstOrDefault();
  loading=false;SelectQuery();
 }
 void SelectQuery()
 {
  if(loading)return;
  var tab=GetTab();
  if(tab is null){current=null;title.Text="";sql.Text="";columnRows.Clear();return;}
  current=draft.Queries.FirstOrDefault(q=>q.Id==tab.QueryDefinitionId);
  if(current is null)
  {
   current=new QueryDefinition{Id="query-"+Guid.NewGuid().ToString("N")[..8],Name=tab.Title+" query"};
   draft.Queries.Add(current);tab.QueryDefinitionId=current.Id;
  }
  title.Text=current.Name;sql.Text=current.Sql;
  columnRows.Clear();foreach(var c in current.Columns)columnRows.Add(new ColumnEdit{Source=c.SourceName,Type=c.DataType,Label=c.Label});
  LoadTab();message.Text="Editing "+tab.Title+". This tab owns its own query and column mapping. Save before switching tabs.";
 }
 void LoadTab()
 {if(loading)return;var tab=GetTab();if(tab is null)return;
  connection.SelectedItem=string.IsNullOrWhiteSpace(tab.ConnectionProfileId)?"(None)":tab.ConnectionProfileId;
  visual.SelectedItem=tab.Visualization.Kind;x.Text=tab.Visualization.XColumn;y.Text=tab.Visualization.YColumn;
  interval.Text=tab.IntervalSeconds.ToString();alarm.IsChecked=tab.AlarmEnabled;
  alarmColumn.Text=tab.AlarmRules.FirstOrDefault()?.Column??"";
  threshold.Text=tab.AlarmRules.FirstOrDefault()?.Threshold.ToString(System.Globalization.CultureInfo.InvariantCulture)??"";
  sound.Text=tab.AlarmRules.FirstOrDefault()?.Sound??"Default";AlarmVisibility();}
 TabConfiguration? GetTab()=>draft.Tabs.FirstOrDefault(t=>t.Id==((queries.SelectedItem as ListBoxItem)?.Tag as string));
 void Save()
 {
  try
  {
   if(current is null)throw new InvalidOperationException("Select or create a query.");
   current.Name=title.Text.Trim();current.Sql=sql.Text;
   columnGrid.CommitEdit(DataGridEditingUnit.Cell,true);columnGrid.CommitEdit(DataGridEditingUnit.Row,true);
   var mapped=new List<ResultColumnDefinition>();
   foreach(var row in columnRows)
   {
    if(string.IsNullOrWhiteSpace(row.Source))continue;
    mapped.Add(new ResultColumnDefinition{SourceName=row.Source.Trim(),DataType=row.Type,Label=string.IsNullOrWhiteSpace(row.Label)?row.Source.Trim():row.Label.Trim()});
   }
   current.Columns=mapped;
   var tab=GetTab();if(tab is not null)
   {
    tab.QueryDefinitionId=current.Id;tab.ConnectionProfileId=connection.SelectedItem as string=="(None)"?"":connection.SelectedItem as string??"";
    tab.Visualization=new VisualizationDefinition{Kind=visual.SelectedItem as string??"Table",XColumn=x.Text.Trim(),YColumn=y.Text.Trim()};
    if(!int.TryParse(interval.Text,out var seconds)||seconds<30||seconds>86400)throw new InvalidDataException("Interval must be 30-86400 seconds.");
    tab.IntervalSeconds=seconds;tab.AlarmEnabled=alarm.IsChecked==true;
    tab.AlarmRules=new();
    if(tab.AlarmEnabled)
    {if(!double.TryParse(threshold.Text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var limit))throw new InvalidDataException("Invalid alarm threshold.");
     tab.AlarmRules.Add(new AlarmRuleDefinition{Id="rule-1",Column=alarmColumn.Text.Trim(),Threshold=limit,Sound=sound.Text.Trim()});}
   }
   var errors=ConfigurationValidator.Validate(draft);if(errors.Count>0)throw new InvalidDataException(string.Join("; ",errors));
   store.Apply(draft);message.Text="Query definition, mapping and tab assignment saved. No SQL executed.";
  }
  catch(Exception ex){message.Text="Not saved: "+ex.Message;}
 }
}
