using System.Windows;
using System.Windows.Markup;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace MonitoringTool.App;

// Scoped to configuration windows, so the approved dashboard theme is untouched.
internal static class ConfigurationTheme
{
 public static void Apply(Window window, string theme = "Dark")
 {
  const string xaml = """
  <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
   <Style TargetType="Button">
    <Setter Property="Background" Value="#394357"/><Setter Property="Foreground" Value="#F4F7FC"/>
    <Setter Property="BorderThickness" Value="0"/><Setter Property="Padding" Value="12,7"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
     <Border x:Name="Surface" Background="{TemplateBinding Background}" CornerRadius="4" Padding="{TemplateBinding Padding}">
      <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
     </Border>
     <ControlTemplate.Triggers>
      <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Surface" Property="Background" Value="#4C607C"/></Trigger>
      <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Surface" Property="Background" Value="#303641"/><Setter Property="Foreground" Value="#A0AABA"/></Trigger>
     </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
   </Style>
   <Style TargetType="ComboBoxItem">
    <Setter Property="Background" Value="#2B3443"/><Setter Property="Foreground" Value="#F3F6FB"/><Setter Property="Padding" Value="9,6"/>
    <Style.Triggers>
     <Trigger Property="IsHighlighted" Value="True"><Setter Property="Background" Value="#345C83"/><Setter Property="Foreground" Value="White"/></Trigger>
     <Trigger Property="IsSelected" Value="True"><Setter Property="Background" Value="#245A83"/><Setter Property="Foreground" Value="White"/></Trigger>
    </Style.Triggers>
   </Style>
   <Style TargetType="ComboBox">
    <Setter Property="Background" Value="#323D4D"/><Setter Property="Foreground" Value="#F3F6FB"/>
    <Setter Property="BorderBrush" Value="#62738C"/><Setter Property="BorderThickness" Value="1"/>
    <Setter Property="MaxDropDownHeight" Value="220"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBox">
     <Grid>
      <Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="3">
       <Grid>
        <ToggleButton Background="Transparent" BorderThickness="0" Focusable="False"
         IsChecked="{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}">
         <ToggleButton.Template><ControlTemplate TargetType="ToggleButton">
          <Grid Background="Transparent"><ContentPresenter HorizontalAlignment="Stretch" VerticalAlignment="Center"/>
          </Grid>
         </ControlTemplate></ToggleButton.Template>
         <Grid>
          <ContentPresenter Margin="9,3,35,3" VerticalAlignment="Center" Content="{Binding SelectionBoxItem,RelativeSource={RelativeSource AncestorType=ComboBox}}" IsHitTestVisible="False"/>
          <TextBlock Text="▼" FontSize="10" Foreground="#E4ECF6" HorizontalAlignment="Right" Margin="0,0,10,0" VerticalAlignment="Center" IsHitTestVisible="False"/>
         </Grid>
        </ToggleButton>
       </Grid>
      </Border>
      <Popup x:Name="PART_Popup" Placement="Bottom" IsOpen="{TemplateBinding IsDropDownOpen}" AllowsTransparency="True" Focusable="False">
       <Border Background="#2B3443" BorderBrush="#62738C" BorderThickness="1">
        <ScrollViewer MaxHeight="220" CanContentScroll="True"><ItemsPresenter/></ScrollViewer>
       </Border>
      </Popup>
     </Grid>
    </ControlTemplate></Setter.Value></Setter>
   </Style>
   <Style TargetType="DataGridColumnHeader">
    <Setter Property="Background" Value="#354255"/><Setter Property="Foreground" Value="#F4F7FC"/>
    <Setter Property="BorderBrush" Value="#53627A"/><Setter Property="BorderThickness" Value="0,0,1,1"/>
    <Setter Property="Padding" Value="8,7"/>
   </Style>
   <Style TargetType="DataGridCell">
    <Setter Property="Background" Value="Transparent"/><Setter Property="Foreground" Value="#F4F7FC"/>
    <Setter Property="BorderBrush" Value="#53627A"/><Setter Property="BorderThickness" Value="0,0,1,1"/>
    <Style.Triggers><Trigger Property="IsSelected" Value="True"><Setter Property="Background" Value="#245A83"/><Setter Property="Foreground" Value="White"/></Trigger></Style.Triggers>
   </Style>
  </ResourceDictionary>
  """;
  var dictionary = (ResourceDictionary)XamlReader.Parse(xaml);
  window.Resources.MergedDictionaries.Add(dictionary);
  window.Loaded += (_, _) => { try { Recolor(window, theme); } catch (Exception) { /* Visual styling must never block configuration access. */ } };
 }
 private static void Recolor(Window window, string theme)
 {
  var light = theme is "Graphite" or "Sandstone" or "Soft Gray" or "Warm Sand" or "Light";
  var bg = theme switch { "Graphite"=>"#DCE3EA", "Ocean"=>"#10283A", "Sandstone"=>"#E9E1D5", "Soft Gray"=>"#DCE2E8", "Warm Sand"=>"#E7E1D6", "Light"=>"#F2F4F7", _=>"#20232B" };
  var surface = theme switch { "Graphite"=>"#F1F4F8", "Ocean"=>"#1B394E", "Sandstone"=>"#F7F0E7", "Soft Gray"=>"#EDF0F3", "Warm Sand"=>"#F2EDE4", "Light"=>"#FFFFFF", _=>"#282D37" };
  var input = theme switch { "Graphite"=>"#D5DEE9", "Ocean"=>"#264C63", "Sandstone"=>"#E5D8C8", "Soft Gray"=>"#D3DAE2", "Warm Sand"=>"#DED5C7", "Light"=>"#EDF0F5", _=>"#323D4D" };
  var ink = light ? "#243246" : "#F4F7FC";
  var accent = theme switch { "Graphite"=>"#425E7B", "Ocean"=>"#12637B", "Sandstone"=>"#785743", _=>"#394357" };
  Brush B(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;
  window.Background=B(bg);window.Foreground=B(ink);
  // Apply to the existing configuration panels without changing their layout or behaviors.
  void Visit(DependencyObject node)
  {
   if(node is Border border && border.Background is SolidColorBrush) border.Background=B(surface);
   if(node is Panel panel && panel.Background is SolidColorBrush)panel.Background=B(surface);
   if(node is ScrollViewer scroll && scroll.Background is SolidColorBrush)scroll.Background=B(surface);
   if(node is TextBlock label) label.Foreground=B(ink);
   if(node is TextBox box){box.Background=B(input);box.Foreground=B(ink);box.CaretBrush=B(ink);}
   if(node is PasswordBox pass){pass.Background=B(input);pass.Foreground=B(ink);}
   if(node is ComboBox combo){combo.Background=B(input);combo.Foreground=B(ink);}
   if(node is ListBox list){list.Background=B(surface);list.Foreground=B(ink);}
   if(node is DataGrid grid){grid.Background=B(input);grid.Foreground=B(ink);grid.RowBackground=B(input);grid.AlternatingRowBackground=B(surface);
     var headerStyle=new Style(typeof(DataGridColumnHeader));headerStyle.Setters.Add(new Setter(Control.BackgroundProperty,B(accent)));headerStyle.Setters.Add(new Setter(Control.ForegroundProperty,B("#FFFFFF")));headerStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(8,7,8,7)));grid.ColumnHeaderStyle=headerStyle;
   }
   if(node is Button button){button.Background=B(accent);button.Foreground=B("#FFFFFF");}
   if(node is CheckBox check)check.Foreground=B(ink);
   foreach(var child in LogicalTreeHelper.GetChildren(node)) if(child is DependencyObject element) Visit(element);
  }
  if(window.Content is DependencyObject content)Visit(content);

 }
}
