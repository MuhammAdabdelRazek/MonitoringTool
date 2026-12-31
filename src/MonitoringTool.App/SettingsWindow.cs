using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MonitoringTool.Core;

namespace MonitoringTool.App;

// Connection owns host/service/username/password. Tabs only reference its ID.
internal sealed class SettingsWindow : Window
{
 private readonly ConfigurationStore _store;
 private readonly Action<MonitoringConfiguration> _onApply;
 private MonitoringConfiguration _draft;
 private readonly ContentControl _sectionContent = new();
 private readonly ComboBox _theme = new(), _layout = new();
 private readonly ComboBox _connections = new(), _tabs = new(), _tabConnection = new(), _mode = new();
 private readonly TextBox _id = new(), _name = new(), _host = new(), _port = new(), _service = new(), _user = new();
 private readonly PasswordBox _password = new();
 private readonly TextBox _query = new(), _interval = new(), _group = new(), _threshold = new();
 private readonly ComboBox _sound = new();
 private readonly CheckBox _alarm = new(){Content="Alarm enabled"};
 private readonly TextBlock _message = new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(8)};
 private ConnectionProfile? _selectedConnection;
 private TabConfiguration? _selectedTab;
 private bool _loading;
 // Session-only passwords: never persisted to JSON or OS vault.
 private readonly Dictionary<string,System.Security.SecureString> _sessionPasswords = new(StringComparer.OrdinalIgnoreCase);
 public SettingsWindow(ConfigurationStore store,Action<MonitoringConfiguration> onApply,string section="Appearance",string? selectedTab=null)
 {
  ConfigurationTheme.Apply(this, store.Load().Theme);
  _store=store;_onApply=onApply;_draft=store.CreateDraft();
  Title="MonitoringTool | "+section;Width=720;Height=650;MinWidth=600;MinHeight=540;
  WindowStartupLocation=WindowStartupLocation.CenterOwner;
  Background=Brush("#20232B");Foreground=Brushes.White;
  var root=new DockPanel{Margin=new Thickness(18)};Content=root;
  var footerBorder=new Border{Background=Brush("#282D37"),CornerRadius=new CornerRadius(8),Padding=new Thickness(12,10,12,10),Margin=new Thickness(0,10,0,0)};
  var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
  footerBorder.Child=footer;DockPanel.SetDock(footerBorder,Dock.Bottom);root.Children.Add(footerBorder);
  foreach(var (label,action) in new (string,RoutedEventHandler)[]{("Save draft",SaveDraft),("Apply",Apply),("Rollback",Rollback),("Close",(_,_)=>Close())})footer.Children.Add(Button(label,action));
  DockPanel.SetDock(_message,Dock.Bottom);root.Children.Add(_message);
  var header=new StackPanel{Margin=new Thickness(8,3,8,12)};
  header.Children.Add(new TextBlock{Text=section=="Queries"?"Queries & tab mapping":section,FontSize=22,FontWeight=FontWeights.SemiBold,Foreground=Brushes.White});
  header.Children.Add(new TextBlock{Text="MonitoringTool  /  Configuration",Foreground=Brush("#AEB9C9"),Margin=new Thickness(0,4,0,0)});
  DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  var contentBorder=new Border{Background=Brush("#252A34"),CornerRadius=new CornerRadius(9),BorderBrush=Brush("#404856"),BorderThickness=new Thickness(1)};
  root.Children.Add(contentBorder);contentBorder.Child=_sectionContent;
  _sectionContent.Content=section switch
  {
   "Connections"=>BuildConnections(),
   "Queries" or "Tab settings"=>BuildTabs(),
   "Help"=>BuildHelp(),
   _=>BuildAppearance()
  };
  RefreshAll();
  Closed+=(_,_)=>{foreach(var secret in _sessionPasswords.Values)secret.Dispose();_sessionPasswords.Clear();};
  if(selectedTab is not null)
  {
   var match=_draft.Tabs.FindIndex(t=>t.Title==selectedTab);
   if(match>=0 && match<_tabs.Items.Count)_tabs.SelectedIndex=match;
  }
  Closed+=(_,_)=>{foreach(var secret in _sessionPasswords.Values)secret.Dispose();_sessionPasswords.Clear();};
 }
 private static SolidColorBrush Brush(string color)=>new((Color)ColorConverter.ConvertFromString(color));
 private static TabItem Section(string title,UIElement content)=>new(){Header=title,Content=content};
 private static Button Button(string title,RoutedEventHandler handler)
 {
  var b=new Button{Content=title,Margin=new Thickness(4),Padding=new Thickness(14,7,14,7),Foreground=Brushes.White,Background=Brush("#384152"),BorderThickness=new Thickness(0),Cursor=System.Windows.Input.Cursors.Hand};
  b.Click+=handler;return b;
 }
 private static StackPanel Form()=>new(){Margin=new Thickness(16)};
 private static void Field(Panel parent,string label,Control input)
 {
  parent.Children.Add(new TextBlock{Text=label,Foreground=Brush("#D6DCE8"),Margin=new Thickness(0,8,0,4)});
  input.Height=30;input.Margin=new Thickness(0,0,0,3);
  input.Foreground=Brushes.White;input.Background=Brush("#323947");
  parent.Children.Add(input);
 }
 private static UIElement Scroll(StackPanel panel)=>new ScrollViewer{Content=panel,Background=Brush("#252A34"),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 private UIElement BuildAppearance()
 {
  var f=Form();Field(f,"Theme",_theme);Field(f,"Default layout",_layout);
  foreach(var item in new[]{"Dark","Soft Gray","Warm Sand","Light","Graphite","Ocean","Sandstone"})_theme.Items.Add(item);
  foreach(var item in new[]{"Compact","Detailed","Focus","Split"})_layout.Items.Add(item);
  f.Children.Add(new TextBlock{Text="Appearance changes are applied only when you click Apply.",Margin=new Thickness(0,15,0,0),Foreground=Brush("#B9C2D2")});
  return Scroll(f);
 }
 private UIElement BuildConnections()
 {
  var f=Form();Field(f,"Connection profile",_connections);
  _connections.SelectionChanged+=(_,_)=>SelectConnection();
  Field(f,"Profile ID (read only)",_id);_id.IsReadOnly=true;Field(f,"Display name",_name);
  Field(f,"Host",_host);Field(f,"Port",_port);Field(f,"Service name",_service);
  Field(f,"Username",_user);Field(f,"Password (session only; never saved to JSON)",_password);
  var actions=new StackPanel{Orientation=Orientation.Horizontal};f.Children.Add(actions);
  actions.Children.Add(Button("New connection",NewConnection));
  actions.Children.Add(Button("Remove connection",RemoveConnection));
  actions.Children.Add(Button("Keep password while Settings is open",KeepPassword));
  f.Children.Add(new TextBlock{Text="Each connection owns its own username and password. Passwords are not stored in Windows Credential Manager or in configuration files. Re-enter them after restarting. No connection is opened in Phase 3.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,15,0,0),Foreground=Brush("#B9C2D2")});
  return Scroll(f);
 }
 private UIElement BuildTabs()
 {
  var f=Form();Field(f,"Monitoring tab",_tabs);_tabs.SelectionChanged+=(_,_)=>SelectTab();
  Field(f,"Tab group",_group);
  Field(f,"Use connection",_tabConnection);Field(f,"Query reference",_query);
  Field(f,"Execution mode",_mode);_mode.Items.Add("OnDemand");_mode.Items.Add("Scheduled");
  Field(f,"Refresh interval (seconds)",_interval);f.Children.Add(_alarm);
  Field(f,"Alarm threshold (optional)",_threshold);
  Field(f,"Alarm sound (configuration preview)",_sound);
  foreach(var option in new[]{"Default","Silent","Custom (later phase)"})_sound.Items.Add(option);
  f.Children.Add(new TextBlock{Text="Alarm sound playback and advanced rules will be implemented and tested in the Alarm Engine phase. These fields only save configuration.",TextWrapping=TextWrapping.Wrap,Foreground=Brush("#B9C2D2"),Margin=new Thickness(0,10,0,0)});
  f.Children.Add(new TextBlock{Text="Tabs only select a connection profile. Username and password belong to that connection, never to the tab.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,15,0,0),Foreground=Brush("#B9C2D2")});
  return Scroll(f);
 }
 private static UIElement BuildHelp()
 {
  var f=Form();f.Children.Add(new TextBlock{Text="Connections: one profile has its own host, service, username and session password.\n\nMonitoring tabs: select which connection to use, plus query and schedule.\n\nApply: validate and save. Rollback: restore previous saved configuration.\n\nDatabase safety: no Oracle calls occur in Phase 3. Passwords are never written to JSON.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.White});return Scroll(f);
 }
 private void RefreshAll()
 {
  _loading=true;
  _selectedConnection=null;_selectedTab=null;
  _theme.SelectedItem=_draft.Theme;_layout.SelectedItem=_draft.Layout;
  _connections.Items.Clear();foreach(var c in _draft.Connections)_connections.Items.Add(c.DisplayName+" ("+c.Id+")");
  _tabs.Items.Clear();foreach(var t in _draft.Tabs)_tabs.Items.Add(t.Title);
  _tabConnection.Items.Clear();_tabConnection.Items.Add("(None)");foreach(var c in _draft.Connections)_tabConnection.Items.Add(c.Id);
  _loading=false;
  if(_connections.Items.Count>0)_connections.SelectedIndex=0;else ClearConnection();
  if(_tabs.Items.Count>0)_tabs.SelectedIndex=0;
 }
 private void ClearConnection(){_id.Text="";_name.Text="";_host.Text="";_port.Text="1521";_service.Text="";_user.Text="";_password.Clear();_selectedConnection=null;}
 private void SelectConnection()
 {
  if(_loading)return;
  CaptureConnection();
  _selectedConnection=_connections.SelectedIndex>=0&&_connections.SelectedIndex<_draft.Connections.Count?_draft.Connections[_connections.SelectedIndex]:null;
  _loading=true;
  if(_selectedConnection is { } c){_id.Text=c.Id;_name.Text=c.DisplayName;_host.Text=c.Host;_port.Text=c.Port.ToString();_service.Text=c.ServiceName;_user.Text=c.Username;_password.Clear();}
  else ClearConnection();
  _loading=false;
 }
 private void CaptureConnection()
 {
  if(_loading||_selectedConnection is null)return;
  _selectedConnection.DisplayName=_name.Text.Trim();_selectedConnection.Host=_host.Text.Trim();_selectedConnection.ServiceName=_service.Text.Trim();_selectedConnection.Username=_user.Text.Trim();
  if(int.TryParse(_port.Text,out int port))_selectedConnection.Port=port;
 }
 private void SelectTab()
 {
  if(_loading)return;
  CaptureTab();
  _selectedTab=_tabs.SelectedIndex>=0&&_tabs.SelectedIndex<_draft.Tabs.Count?_draft.Tabs[_tabs.SelectedIndex]:null;
  if(_selectedTab is null)return;
  _loading=true;
  _tabConnection.SelectedItem=string.IsNullOrWhiteSpace(_selectedTab.ConnectionProfileId)?"(None)":_selectedTab.ConnectionProfileId;
  _group.Text=_selectedTab.Group;_query.Text=_selectedTab.QueryReference;_mode.SelectedItem=_selectedTab.ExecutionMode;
  _interval.Text=_selectedTab.IntervalSeconds.ToString();_alarm.IsChecked=_selectedTab.AlarmEnabled;
  _threshold.Text=_selectedTab.AlarmThreshold?.ToString(System.Globalization.CultureInfo.InvariantCulture)??"";
  _sound.SelectedItem=_selectedTab.AlarmSound;
  _loading=false;
 }
 private void CaptureTab()
 {
  if(_loading||_selectedTab is null)return;
  _selectedTab.ConnectionProfileId=_tabConnection.SelectedItem is string id&&id!="(None)"?id:"";
  _selectedTab.Group=_group.Text.Trim();
  _selectedTab.AlarmSound=_sound.SelectedItem as string??"Default";
  _selectedTab.AlarmThreshold=double.TryParse(_threshold.Text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var threshold)?threshold:null;
  _selectedTab.QueryReference=_query.Text.Trim();_selectedTab.ExecutionMode=_mode.SelectedItem as string??"OnDemand";
  if(int.TryParse(_interval.Text,out int interval))_selectedTab.IntervalSeconds=interval;
  _selectedTab.AlarmEnabled=_alarm.IsChecked==true;
 }
 private bool Capture()
 {
  if(_selectedConnection is not null&&!int.TryParse(_port.Text,out _)){_message.Text="Invalid connection port.";return false;}
  if(_selectedTab is not null&&!int.TryParse(_interval.Text,out _)){_message.Text="Invalid refresh interval.";return false;}
  if(_selectedTab is not null&&!string.IsNullOrWhiteSpace(_threshold.Text)&&!double.TryParse(_threshold.Text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out _)){_message.Text="Invalid alarm threshold.";return false;}
  CaptureConnection();CaptureTab();
  if(_theme.SelectedItem is string theme)_draft.Theme=theme;
  if(_layout.SelectedItem is string layout)_draft.Layout=layout;
  var errors=ConfigurationValidator.Validate(_draft);
  if(errors.Count>0){_message.Text=string.Join("; ",errors);return false;}
  return true;
 }
 private void NewConnection(object sender,RoutedEventArgs e)
 {
  if(!Capture())return;
  var id="connection-"+(_draft.Connections.Count+1);
  while(_draft.Connections.Any(c=>c.Id==id))id="connection-"+Guid.NewGuid().ToString("N")[..6];
  _draft.Connections.Add(new ConnectionProfile{Id=id,DisplayName="New connection",Port=1521});
  RefreshAll();_connections.SelectedIndex=_draft.Connections.Count-1;

 }
 private void RemoveConnection(object sender,RoutedEventArgs e)
 {
  if(_selectedConnection is null)return;
  var id=_selectedConnection.Id;
  if(_draft.Tabs.Any(t=>t.ConnectionProfileId==id)){_message.Text="Unassign this connection from its tabs before deleting it.";return;}
  _draft.Connections.Remove(_selectedConnection);
  if(_sessionPasswords.Remove(id,out var secret))secret.Dispose();
  RefreshAll();
 }
 private void KeepPassword(object sender,RoutedEventArgs e)
 {
  if(_selectedConnection is null){_message.Text="Select a connection first.";return;}
  if(_password.SecurePassword.Length==0){_message.Text="Enter a password first.";return;}
  if(_sessionPasswords.Remove(_selectedConnection.Id,out var old))old.Dispose();
  _sessionPasswords[_selectedConnection.Id]=_password.SecurePassword;
  _password.Clear();_message.Text="Password kept only until this Settings window closes. No Oracle connection opened.";
 }
 private void SaveDraft(object sender,RoutedEventArgs e)
 {
  if(!Capture())return;
  try
  {
   var path=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MonitoringTool","settings.draft.json");
   System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
   System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(_draft,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
   _message.Text="Draft saved (no passwords).";
  }
  catch(Exception ex){_message.Text="Draft failed: "+ex.Message;}
 }
 private void Apply(object sender,RoutedEventArgs e)
 {
  if(!Capture())return;
  try{_store.Apply(_draft);_onApply(_draft);_message.Text="Configuration saved. No database operation.";}
  catch(Exception ex){_message.Text="Apply failed: "+ex.Message;}
 }
 private void Rollback(object sender,RoutedEventArgs e)
 {
  try{_store.Rollback();_draft=_store.CreateDraft();RefreshAll();_onApply(_draft);_message.Text="Previous configuration restored.";}
  catch(Exception ex){_message.Text="Rollback unavailable: "+ex.Message;}
 }
}
