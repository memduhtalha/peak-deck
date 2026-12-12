// The right-click menu in the look of the radio: dark glass with a silver rim.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace RetroDeck
{
    static class MenuStyle
    {
        const string Xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <LinearGradientBrush x:Key='Glass' StartPoint='0,0' EndPoint='0,1'>
    <GradientStop Color='#FF23262D' Offset='0'/><GradientStop Color='#FF0C0D11' Offset='1'/>
  </LinearGradientBrush>
  <LinearGradientBrush x:Key='Silver' StartPoint='0,0' EndPoint='0,1'>
    <GradientStop Color='#FFF4F5F7' Offset='0'/><GradientStop Color='#FF6D727C' Offset='0.55'/><GradientStop Color='#FFD6D9DE' Offset='1'/>
  </LinearGradientBrush>
  <LinearGradientBrush x:Key='Chosen' StartPoint='0,0' EndPoint='0,1'>
    <GradientStop Color='#FFF1F3F6' Offset='0'/><GradientStop Color='#FFB4B9C3' Offset='1'/>
  </LinearGradientBrush>

  <Style TargetType='ContextMenu'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='#FFE9EBEF'/>
    <Setter Property='FontFamily' Value='Bahnschrift, Segoe UI'/>
    <Setter Property='FontSize' Value='13.5'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ContextMenu'>
          <Border Background='{StaticResource Glass}' BorderBrush='{StaticResource Silver}' BorderThickness='1.5' CornerRadius='9' Padding='4'>
            <ScrollViewer VerticalScrollBarVisibility='Auto' MaxHeight='720'>
              <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/>
            </ScrollViewer>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='MenuItem'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='#FFE9EBEF'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='MenuItem'>
          <Grid>
            <Border x:Name='Row' Background='Transparent' CornerRadius='5' Padding='6,4'>
              <Grid>
                <Grid.ColumnDefinitions>
                  <ColumnDefinition Width='20'/><ColumnDefinition Width='*'/><ColumnDefinition Width='22'/>
                </Grid.ColumnDefinitions>
                <Ellipse x:Name='Dot' Width='7' Height='7' Fill='#FF5CC8FF' Visibility='Hidden' HorizontalAlignment='Left' Margin='3,0,0,0'/>
                <ContentPresenter Grid.Column='1' ContentSource='Header' VerticalAlignment='Center' RecognizesAccessKey='False'/>
                <Path x:Name='Arrow' Grid.Column='2' Data='M0,0 L5,4 L0,8 Z' Fill='{TemplateBinding Foreground}' Visibility='Hidden' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,3,0'/>
              </Grid>
            </Border>
            <Popup x:Name='PART_Popup' Placement='Right' HorizontalOffset='2' VerticalOffset='-6' AllowsTransparency='True' Focusable='False' IsOpen='{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}'>
              <Border Background='{StaticResource Glass}' BorderBrush='{StaticResource Silver}' BorderThickness='1.5' CornerRadius='9' Padding='4'>
                <ScrollViewer VerticalScrollBarVisibility='Auto' MaxHeight='640'>
                  <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'><Setter TargetName='Dot' Property='Visibility' Value='Visible'/></Trigger>
            <Trigger Property='HasItems' Value='True'><Setter TargetName='Arrow' Property='Visibility' Value='Visible'/></Trigger>
            <Trigger Property='IsHighlighted' Value='True'>
              <Setter TargetName='Row' Property='Background' Value='{StaticResource Chosen}'/>
              <Setter Property='Foreground' Value='#FF101216'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='{x:Static MenuItem.SeparatorStyleKey}' TargetType='Separator'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Separator'><Border Height='1' Margin='8,4' Background='#FF4A4E58'/></ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";

        static ResourceDictionary resources;

        public static void Apply(ContextMenu menu)
        {
            if (resources == null) resources = (ResourceDictionary)XamlReader.Parse(Xaml);
            menu.Resources = resources;
            menu.Style = (Style)resources[typeof(ContextMenu)];
        }
    }
}
