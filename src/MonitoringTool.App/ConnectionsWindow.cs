using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MonitoringTool.Core;

namespace MonitoringTool.App;

// Explicit connection CRUD. All changes are local until Save; no Oracle calls.
internal sealed class ConnectionsWindow : Window
{
 readonly ConfigurationStore store;
 MonitoringConfiguration draft;
 readonly ListBox list = new();
 readonly TextBox search = new(), name = new(), host = new(), port = new(), service = new(), username = new(), connectTimeout = new(), commandTimeout = new(), maxRows = new();
 readonly PasswordBox password = new();
 readonly TextBlock id = new(), usedBy = new(), status = new();
 readonly Button save = new(){Content="Save changes"}, cancel = new(){Content="Cancel edit"};
 ConnectionProfile? selected;
 bool editing, loading;
 static SolidColorBrush B(string color)=>new((Color)ColorConverter.ConvertFromString(color));
 public ConnectionsWindow(ConfigurationStore configurationStore)
 {
  ConfigurationTheme.Apply(this, configurationStore.Load().Theme);
  store=configurationStore;draft=store.CreateDraft();
  Title="MonitoringTool | Connections";Width=1020;Height=700;MinWidth=790;MinHeight=540;
  WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=B("#20232B");Foreground=Brushes.White;
  var root=new DockPanel{Margin=new Thickness(20)};Content=root;
  var title=new TextBlock{Text="Connections",FontSize=25,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,14)};
  DockPanel.SetDock(title,Dock.Top);root.Children.Add(title);
  var bottom=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
  DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
  bottom.Children.Add(Button("Close",(_,_)=>Close()));
  bottom.Children.Add(Button("Apply all",(_,_)=>ApplyAll()));
  var content=new Grid();content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(285)});
  content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});root.Children.Add(content);
  var left=new DockPanel{Margin=new Thickness(0,0,16,0),Background=B("#252A34")};Grid.SetColumn(left,0);content.Children.Add(left);
  search.Margin=new Thickness(10);search.Height=32;search.ToolTip="Search connections by name or ID";search.Background=B("#323947");search.Foreground=Brushes.White;search.TextChanged+=(_,_)=>RefreshList(selected?.Id);
  var searchLabel=new TextBlock{Text="Search connections",Margin=new Thickness(10,10,10,0),Foreground=B("#CFD9E9")};DockPanel.SetDock(searchLabel,Dock.Top);left.Children.Add(searchLabel);
  DockPanel.SetDock(search,Dock.Top);left.Children.Add(search);
  var buttons=new WrapPanel{Margin=new Thickness(8)};DockPanel.SetDock(buttons,Dock.Bottom);left.Children.Add(buttons);
  buttons.Children.Add(Button("+ Add",(_,_)=>Add()));
  buttons.Children.Add(Button("Duplicate",(_,_)=>Duplicate()));
  buttons.Children.Add(Button("Delete",(_,_)=>Delete()));
  list.Background=B("#252A34");list.Foreground=Brushes.White;list.BorderThickness=new Thickness(0);
  list.SelectionChanged+=(_,_)=>Select();left.Children.Add(list);
  var right=new DockPanel{Background=B("#252A34"),Margin=new Thickness(0)};Grid.SetColumn(right,1);content.Children.Add(right);
  var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(14,10,14,10)};
  DockPanel.SetDock(actions,Dock.Bottom);right.Children.Add(actions);
  actions.Children.Add(Button("Edit",(_,_)=>BeginEdit()));
  save.Margin=new Thickness(10,4,6,4);save.Padding=new Thickness(14,7,14,7);save.Background=B("#245B83");save.Foreground=Brushes.White;save.BorderThickness=new Thickness(0);
  save.Click+=(_,_)=>SaveEdit();actions.Children.Add(save);
  cancel.Margin=new Thickness(6,4,6,4);cancel.Padding=new Thickness(14,7,14,7);cancel.Background=B("#394357");cancel.Foreground=Brushes.White;cancel.BorderThickness=new Thickness(0);
  cancel.Click+=(_,_)=>CancelEdit();actions.Children.Add(cancel);
  status.Margin=new Thickness(14,0,14,8);status.TextWrapping=TextWrapping.Wrap;status.Foreground=B("#B8D9EE");DockPanel.SetDock(status,Dock.Bottom);right.Children.Add(status);
  var form=new StackPanel{Margin=new Thickness(20)};
  form.Children.Add(new TextBlock{Text="Connection details",FontSize=19,Margin=new Thickness(0,0,0,10)});
  form.Children.Add(new TextBlock{Text="Profile ID (stable)",Foreground=B("#CFD9E9"),Margin=new Thickness(0,4,0,4)});
  id.Foreground=B("#8EA7C9");id.Margin=new Thickness(0,0,0,10);form.Children.Add(id);
  Field(form,"Display name",name);Field(form,"Host",host);Field(form,"Port",port);
  Field(form,"Service name",service);Field(form,"Username",username);
  Field(form,"Password (session only; not saved)",password);
  var advancedFields=new StackPanel{Margin=new Thickness(8,8,8,8)};
  Field(advancedFields,"Connection timeout (seconds, 1-60)",connectTimeout);
  Field(advancedFields,"Command timeout (seconds, 1-300)",commandTimeout);
  Field(advancedFields,"Maximum returned rows (1-100000)",maxRows);
  advancedFields.Children.Add(new TextBlock{Text="Mandatory: pooling disabled, no automatic retry, cleanup evidence and read-only permissions. These will be enforced in the Oracle integration phase.",TextWrapping=TextWrapping.Wrap,Foreground=B("#B8D9EE"),Margin=new Thickness(0,8,0,0)});
  form.Children.Add(new Expander{Header="Advanced connection safety",Content=advancedFields,IsExpanded=false,Foreground=Brushes.White,Margin=new Thickness(0,14,0,4)});
  usedBy.TextWrapping=TextWrapping.Wrap;usedBy.Margin=new Thickness(0,12,0,0);form.Children.Add(usedBy);
  right.Children.Add(new ScrollViewer{Content=form,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  RefreshList(null);SetEditing(false);
 }
 static Button Button(string text,RoutedEventHandler click)
 {
  var b=new Button{Content=text,Margin=new Thickness(4),Padding=new Thickness(13,7,13,7),Background=B("#394357"),Foreground=Brushes.White,BorderThickness=new Thickness(0)};
  b.Click+=click;return b;
 }
 static void Field(Panel parent,string caption,FrameworkElement input)
 {
  parent.Children.Add(new TextBlock{Text=caption,Margin=new Thickness(0,9,0,4),Foreground=B("#CFD9E9")});
  input.Margin=new Thickness(0,0,0,2);input.Height=29;
  if(input is Control c){c.Background=B("#323947");c.Foreground=Brushes.White;}
  parent.Children.Add(input);
 }
 void RefreshList(string? keep)
 {
  loading=true;list.Items.Clear();
  foreach(var c in draft.Connections.Where(c=>c.DisplayName.Contains(search.Text,StringComparison.OrdinalIgnoreCase)||c.Id.Contains(search.Text,StringComparison.OrdinalIgnoreCase)))
   list.Items.Add(new ListBoxItem{Content=c.DisplayName,Tag=c.Id,Padding=new Thickness(7)});
  var target=list.Items.OfType<ListBoxItem>().FirstOrDefault(x=>(string)x.Tag==keep);
  list.SelectedItem=target??list.Items.OfType<ListBoxItem>().FirstOrDefault();loading=false;Select();
 }
 void Select()
 {
  if(loading)return;
  if(editing){status.Text="Save or cancel your current edit before selecting another connection.";RefreshSelection();return;}
  selected=draft.Connections.FirstOrDefault(c=>c.Id==((list.SelectedItem as ListBoxItem)?.Tag as string));
  Display();
 }
 void RefreshSelection()
 {
  loading=true;list.SelectedItem=list.Items.OfType<ListBoxItem>().FirstOrDefault(x=>(string)x.Tag==selected?.Id);loading=false;
 }
 void Display()
 {
  id.Text=selected?.Id??"";name.Text=selected?.DisplayName??"";host.Text=selected?.Host??"";
  port.Text=selected?.Port.ToString()??"1521";service.Text=selected?.ServiceName??"";username.Text=selected?.Username??"";connectTimeout.Text=(selected?.ConnectionTimeoutSeconds??10).ToString();commandTimeout.Text=(selected?.CommandTimeoutSeconds??30).ToString();maxRows.Text=(selected?.MaximumRows??1000).ToString();password.Clear();
  var tabs=selected is null?new List<string>():draft.Tabs.Where(t=>t.ConnectionProfileId==selected.Id).Select(t=>t.Title).ToList();
  usedBy.Text="Used by tabs: "+(tabs.Count==0?"None":string.Join(", ",tabs));
  SetEditing(false);
 }
 void SetEditing(bool value)
 {
  editing=value;
  foreach(var c in new[]{name,host,port,service,username,connectTimeout,commandTimeout,maxRows})c.IsReadOnly=!value;
  password.IsEnabled=value;save.IsEnabled=value;cancel.IsEnabled=value;
 }
 void BeginEdit(){if(selected is null)return;SetEditing(true);status.Text="Editing: changes are not applied until Save changes and Apply all.";}
 void CancelEdit(){Display();status.Text="Edit cancelled.";}
 void SaveEdit()
 {
  if(selected is null)return;
  if(string.IsNullOrWhiteSpace(name.Text)||!int.TryParse(port.Text,out var p)||p<1||p>65535){status.Text="Name and valid port (1-65535) are required.";return;}
  if(!int.TryParse(connectTimeout.Text,out var ct)||ct<1||ct>60||!int.TryParse(commandTimeout.Text,out var qt)||qt<1||qt>300||!int.TryParse(maxRows.Text,out var mr)||mr<1||mr>100000){status.Text="Invalid advanced safety limits.";return;}
  selected.ConnectionTimeoutSeconds=ct;selected.CommandTimeoutSeconds=qt;selected.MaximumRows=mr;
  selected.DisplayName=name.Text.Trim();selected.Host=host.Text.Trim();selected.Port=p;selected.ServiceName=service.Text.Trim();selected.Username=username.Text.Trim();
  if(password.SecurePassword.Length>0)status.Text="Profile saved in draft. Password was NOT persisted; re-enter when connection execution is implemented.";
  else status.Text="Profile saved in draft. Click Apply all to persist.";
  password.Clear();SetEditing(false);RefreshList(selected.Id);
 }
 void Add()
 {
  if(editing){status.Text="Save or cancel edit first.";return;}
  var c=new ConnectionProfile{Id="connection-"+Guid.NewGuid().ToString("N")[..8],DisplayName="New connection",Port=1521};
  draft.Connections.Add(c);search.Clear();RefreshList(c.Id);BeginEdit();
 }
 void Duplicate()
 {
  if(editing||selected is null)return;
  var c=new ConnectionProfile{Id="connection-"+Guid.NewGuid().ToString("N")[..8],DisplayName=selected.DisplayName+" copy",Host=selected.Host,Port=selected.Port,ServiceName=selected.ServiceName,Username=selected.Username,ConnectionTimeoutSeconds=selected.ConnectionTimeoutSeconds,CommandTimeoutSeconds=selected.CommandTimeoutSeconds,MaximumRows=selected.MaximumRows};
  draft.Connections.Add(c);search.Clear();RefreshList(c.Id);status.Text="Duplicated profile without password. Click Apply all to persist.";
 }
 void Delete()
 {
  if(editing||selected is null)return;
  var count=draft.Tabs.Count(t=>t.ConnectionProfileId==selected.Id);
  if(count>0){status.Text=$"Cannot delete: used by {count} tab(s). Reassign them first.";return;}
  if(MessageBox.Show($"Delete {selected.DisplayName}?","Confirm deletion",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
  draft.Connections.Remove(selected);selected=null;RefreshList(null);status.Text="Deleted from draft. Click Apply all to persist.";
 }
 void ApplyAll()
 {
  if(editing){status.Text="Save or cancel edit first.";return;}
  try{store.Apply(draft);status.Text="Saved connection profiles. No Oracle connections opened.";}
  catch(Exception ex){status.Text="Save failed: "+ex.Message;}
 }
}
