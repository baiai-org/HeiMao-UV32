using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace HeiMaoUV32Tool
{
    public static class WpfTheme
    {
        public static readonly Color CCanvas = Color.FromRgb(245, 245, 247);
        public static readonly Color CSidebar = Color.FromRgb(236, 236, 242);
        public static readonly Color CCard = Colors.White;
        public static readonly Color CBorder = Color.FromRgb(226, 226, 234);
        public static readonly Color CDivider = Color.FromRgb(236, 236, 243);
        public static readonly Color CText = Color.FromRgb(28, 28, 30);
        public static readonly Color CSub = Color.FromRgb(110, 110, 120);
        public static readonly Color CBlue = Color.FromRgb(0, 122, 255);
        public static readonly Color CViolet = Color.FromRgb(124, 77, 255);
        public static readonly Color CGreen = Color.FromRgb(42, 185, 108);
        public static readonly Color COrange = Color.FromRgb(242, 138, 24);
        public static readonly Color CCyan = Color.FromRgb(26, 178, 238);
        public static readonly Color CRed = Color.FromRgb(255, 59, 48);
        public static readonly Color CPill = Color.FromRgb(232, 232, 240);
        public static readonly Color CGlass = Color.FromRgb(19, 21, 32);

        public static readonly SolidColorBrush BrCanvas = Freeze(CCanvas);
        public static readonly SolidColorBrush BrSidebar = Freeze(CSidebar);
        public static readonly SolidColorBrush BrCard = Freeze(CCard);
        public static readonly SolidColorBrush BrBorder = Freeze(CBorder);
        public static readonly SolidColorBrush BrDivider = Freeze(CDivider);
        public static readonly SolidColorBrush BrText = Freeze(CText);
        public static readonly SolidColorBrush BrSub = Freeze(CSub);
        public static readonly SolidColorBrush BrBlue = Freeze(CBlue);
        public static readonly SolidColorBrush BrViolet = Freeze(CViolet);
        public static readonly SolidColorBrush BrGreen = Freeze(CGreen);
        public static readonly SolidColorBrush BrOrange = Freeze(COrange);
        public static readonly SolidColorBrush BrCyan = Freeze(CCyan);
        public static readonly SolidColorBrush BrRed = Freeze(CRed);
        public static readonly SolidColorBrush BrPill = Freeze(CPill);
        public static readonly SolidColorBrush BrGlass = Freeze(CGlass);

        public static readonly FontFamily UiFont = new FontFamily("Microsoft YaHei UI, Segoe UI");
        public static readonly FontFamily MonoFont = new FontFamily("Consolas, Courier New");

        private static SolidColorBrush Freeze(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static DropShadowEffect SoftCardShadow()
        {
            var s = new DropShadowEffect
            {
                Color = Color.FromRgb(15, 20, 40),
                BlurRadius = 14,
                ShadowDepth = 2,
                Direction = 270,
                Opacity = 0.055
            };
            s.Freeze();
            return s;
        }

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        public static void EnableCrispDpi()
        {
            try { SetProcessDPIAware(); } catch { }
        }

        public static BitmapSource ToBitmapSource(System.Drawing.Bitmap bmp)
        {
            if (bmp == null) return null;
            IntPtr hBmp = bmp.GetHbitmap();
            try
            {
                var src = Imaging.CreateBitmapSourceFromHBitmap(
                    hBmp, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
                return src;
            }
            finally { DeleteObject(hBmp); }
        }

        public static ResourceDictionary CreateResources()
        {
            string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

  <!-- Apple Pill Button Base -->
  <Style x:Key='AppleBtnBase' TargetType='Button'>
    <Setter Property='FontFamily' Value='Microsoft YaHei UI, Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='Foreground' Value='White'/>
    <Setter Property='Background' Value='#007AFF'/>
    <Setter Property='Padding' Value='14,7'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='9'
                  BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'
                  Padding='{TemplateBinding Padding}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Opacity' Value='0.88'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='bd' Property='Opacity' Value='0.74'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter TargetName='bd' Property='Opacity' Value='0.45'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='BtnBlue' TargetType='Button' BasedOn='{StaticResource AppleBtnBase}'>
    <Setter Property='Background' Value='#007AFF'/>
  </Style>
  <Style x:Key='BtnViolet' TargetType='Button' BasedOn='{StaticResource AppleBtnBase}'>
    <Setter Property='Background' Value='#7C4DFF'/>
  </Style>
  <Style x:Key='BtnGreen' TargetType='Button' BasedOn='{StaticResource AppleBtnBase}'>
    <Setter Property='Background' Value='#2AB96C'/>
  </Style>
  <Style x:Key='BtnOrange' TargetType='Button' BasedOn='{StaticResource AppleBtnBase}'>
    <Setter Property='Background' Value='#F28A18'/>
  </Style>
  <Style x:Key='BtnSoft' TargetType='Button' BasedOn='{StaticResource AppleBtnBase}'>
    <Setter Property='Background' Value='#EAEAF2'/>
    <Setter Property='Foreground' Value='#1C1C1E'/>
    <Setter Property='FontWeight' Value='Normal'/>
  </Style>
  <Style x:Key='BtnDangerSoft' TargetType='Button' BasedOn='{StaticResource AppleBtnBase}'>
    <Setter Property='Background' Value='#FDECEC'/>
    <Setter Property='Foreground' Value='#D93025'/>
    <Setter Property='FontWeight' Value='Normal'/>
  </Style>

  <!-- Apple TextBox -->
  <Style x:Key='AppleTextBox' TargetType='TextBox'>
    <Setter Property='FontFamily' Value='Microsoft YaHei UI, Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Foreground' Value='#1C1C1E'/>
    <Setter Property='Background' Value='#F8F8FB'/>
    <Setter Property='BorderBrush' Value='#DCDCE6'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='8,5'/>
    <Setter Property='VerticalContentAlignment' Value='Center'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <Border x:Name='bd' Background='{TemplateBinding Background}'
                  BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'
                  CornerRadius='8'>
            <ScrollViewer x:Name='PART_ContentHost' Margin='2,0'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsKeyboardFocused' Value='True'>
              <Setter TargetName='bd' Property='BorderBrush' Value='#007AFF'/>
              <Setter TargetName='bd' Property='Background' Value='White'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Apple Rounded ComboBox -->
  <Style x:Key='AppleComboBox' TargetType='ComboBox'>
    <Setter Property='FontFamily' Value='Microsoft YaHei UI, Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Foreground' Value='#1C1C1E'/>
    <Setter Property='Background' Value='#F8F8FB'/>
    <Setter Property='BorderBrush' Value='#DCDCE6'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Height' Value='30'/>
    <Setter Property='Padding' Value='9,0,26,0'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBox'>
          <Grid>
            <ToggleButton x:Name='ToggleButton' Focusable='False'
                          IsChecked='{Binding Path=IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                          ClickMode='Press'>
              <ToggleButton.Template>
                <ControlTemplate TargetType='ToggleButton'>
                  <Border x:Name='cbBd' Background='{Binding Background, RelativeSource={RelativeSource AncestorType=ComboBox}}'
                          BorderBrush='{Binding BorderBrush, RelativeSource={RelativeSource AncestorType=ComboBox}}'
                          BorderThickness='1' CornerRadius='8'>
                    <Grid>
                      <Path Data='M 0 0 L 4 4 L 8 0' Stroke='#6E6E78' StrokeThickness='1.6'
                            StrokeStartLineCap='Round' StrokeEndLineCap='Round'
                            HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,10,0'/>
                    </Grid>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'>
                      <Setter TargetName='cbBd' Property='BorderBrush' Value='#007AFF'/>
                      <Setter TargetName='cbBd' Property='Background' Value='White'/>
                    </Trigger>
                    <Trigger Property='IsChecked' Value='True'>
                      <Setter TargetName='cbBd' Property='BorderBrush' Value='#007AFF'/>
                      <Setter TargetName='cbBd' Property='Background' Value='White'/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter x:Name='ContentSite' IsHitTestVisible='False'
                              Content='{TemplateBinding SelectionBoxItem}'
                              ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                              Margin='10,0,26,0' VerticalAlignment='Center' HorizontalAlignment='Left'/>
            <Popup x:Name='Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}'
                   AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
              <Border x:Name='DropDownBorder' MinWidth='{TemplateBinding ActualWidth}' MaxHeight='280'
                      Margin='0,3,0,0' Background='White' BorderBrush='#DCDCE6' BorderThickness='1' CornerRadius='9' Padding='3'>
                <ScrollViewer VerticalScrollBarVisibility='Auto'>
                  <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Contained'/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
    <Setter Property='ItemContainerStyle'>
      <Setter.Value>
        <Style TargetType='ComboBoxItem'>
          <Setter Property='Padding' Value='8,5'/>
          <Setter Property='FontSize' Value='12.5'/>
          <Setter Property='Template'>
            <Setter.Value>
              <ControlTemplate TargetType='ComboBoxItem'>
                <Border x:Name='itBd' Background='Transparent' CornerRadius='6' Padding='{TemplateBinding Padding}'>
                  <ContentPresenter/>
                </Border>
                <ControlTemplate.Triggers>
                  <Trigger Property='IsHighlighted' Value='True'>
                    <Setter TargetName='itBd' Property='Background' Value='#EBF4FF'/>
                    <Setter Property='Foreground' Value='#007AFF'/>
                  </Trigger>
                  <Trigger Property='IsSelected' Value='True'>
                    <Setter Property='FontWeight' Value='SemiBold'/>
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
        </Style>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Authentic iOS / macOS Toggle Switch -->
  <Style x:Key='AppleToggle' TargetType='CheckBox'>
    <Setter Property='FontFamily' Value='Microsoft YaHei UI, Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Foreground' Value='#1C1C1E'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='VerticalAlignment' Value='Center'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='CheckBox'>
          <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
            <Border x:Name='track' Width='38' Height='21' CornerRadius='10.5' Background='#D2D2DC' VerticalAlignment='Center'>
              <Border x:Name='knob' Width='17' Height='17' CornerRadius='8.5' Background='White'
                      HorizontalAlignment='Left' Margin='2,0,0,0'>
                <Border.Effect>
                  <DropShadowEffect Color='#000000' BlurRadius='4' ShadowDepth='1' Opacity='0.18'/>
                </Border.Effect>
              </Border>
            </Border>
            <ContentPresenter Margin='9,0,0,0' VerticalAlignment='Center'/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='track' Property='Background' Value='#2AB96C'/>
              <Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/>
              <Setter TargetName='knob' Property='Margin' Value='0,0,2,0'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Sleek Vertical Apple Audio Slider (Zero WinXP ticks!) -->
  <Style x:Key='AppleEqSlider' TargetType='Slider'>
    <Setter Property='Orientation' Value='Vertical'/>
    <Setter Property='Minimum' Value='-12'/>
    <Setter Property='Maximum' Value='12'/>
    <Setter Property='TickFrequency' Value='1'/>
    <Setter Property='IsSnapToTickEnabled' Value='True'/>
    <Setter Property='SmallChange' Value='1'/>
    <Setter Property='LargeChange' Value='3'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Slider'>
          <Grid Width='32'>
            <Border Width='5' CornerRadius='2.5' Background='#E4E4EE' HorizontalAlignment='Center' Margin='0,8'/>
            <!-- 0 dB center tick mark -->
            <Border Height='2' Width='14' Background='#C8C8D4' VerticalAlignment='Center' HorizontalAlignment='Center'/>
            <Track x:Name='PART_Track' Margin='0,4'>
              <Track.DecreaseRepeatButton>
                <RepeatButton Command='Slider.DecreaseLarge' Focusable='False'>
                  <RepeatButton.Template>
                    <ControlTemplate TargetType='RepeatButton'>
                      <Border Width='5' CornerRadius='2.5' Background='{Binding Foreground, RelativeSource={RelativeSource AncestorType=Slider}}' HorizontalAlignment='Center'/>
                    </ControlTemplate>
                  </RepeatButton.Template>
                </RepeatButton>
              </Track.DecreaseRepeatButton>
              <Track.IncreaseRepeatButton>
                <RepeatButton Command='Slider.IncreaseLarge' Focusable='False'>
                  <RepeatButton.Template>
                    <ControlTemplate TargetType='RepeatButton'>
                      <Border Width='5' Background='Transparent'/>
                    </ControlTemplate>
                  </RepeatButton.Template>
                </RepeatButton>
              </Track.IncreaseRepeatButton>
              <Track.Thumb>
                <Thumb Width='18' Height='18'>
                  <Thumb.Template>
                    <ControlTemplate TargetType='Thumb'>
                      <Border x:Name='th' Width='18' Height='18' CornerRadius='9' Background='White'
                              BorderBrush='{Binding Foreground, RelativeSource={RelativeSource AncestorType=Slider}}' BorderThickness='2'>
                        <Border.Effect>
                          <DropShadowEffect Color='#000000' BlurRadius='5' ShadowDepth='1' Opacity='0.18'/>
                        </Border.Effect>
                      </Border>
                      <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                          <Setter TargetName='th' Property='Width' Value='20'/>
                          <Setter TargetName='th' Property='Height' Value='20'/>
                          <Setter TargetName='th' Property='CornerRadius' Value='10'/>
                        </Trigger>
                      </ControlTemplate.Triggers>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Seamless Apple In-Grid Borderless ComboBox (blends cleanly into DataGrid rows!) -->
  <Style x:Key='AppleCellCombo' TargetType='ComboBox'>
    <Setter Property='FontFamily' Value='Microsoft YaHei UI, Segoe UI'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Foreground' Value='#1C1C1E'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='BorderBrush' Value='Transparent'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Height' Value='28'/>
    <Setter Property='VerticalAlignment' Value='Center'/>
    <Setter Property='HorizontalAlignment' Value='Stretch'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBox'>
          <Grid>
            <ToggleButton x:Name='ToggleButton' Focusable='False'
                          IsChecked='{Binding Path=IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                          ClickMode='Press'>
              <ToggleButton.Template>
                <ControlTemplate TargetType='ToggleButton'>
                  <Border x:Name='cellBd' Background='Transparent' BorderBrush='Transparent' BorderThickness='1' CornerRadius='6'>
                    <Grid>
                      <Path x:Name='chev' Data='M 0 0 L 2.8 2.8 L 5.6 0' Stroke='#A0A0B0' StrokeThickness='1.35'
                            StrokeStartLineCap='Round' StrokeEndLineCap='Round'
                            HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,5,0'/>
                    </Grid>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'>
                      <Setter TargetName='cellBd' Property='Background' Value='White'/>
                      <Setter TargetName='cellBd' Property='BorderBrush' Value='#D2D8E6'/>
                      <Setter TargetName='chev' Property='Stroke' Value='#007AFF'/>
                    </Trigger>
                    <Trigger Property='IsChecked' Value='True'>
                      <Setter TargetName='cellBd' Property='Background' Value='White'/>
                      <Setter TargetName='cellBd' Property='BorderBrush' Value='#007AFF'/>
                      <Setter TargetName='chev' Property='Stroke' Value='#007AFF'/>
                    </Trigger>
                    <Trigger Property='IsEnabled' Value='False'>
                      <Setter TargetName='chev' Property='Visibility' Value='Collapsed'/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter x:Name='ContentSite' IsHitTestVisible='False'
                              Content='{TemplateBinding SelectionBoxItem}'
                              ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                              Margin='5,0,15,0' VerticalAlignment='Center' HorizontalAlignment='Left'/>
            <Popup x:Name='Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}'
                   AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
              <Border MinWidth='{TemplateBinding ActualWidth}' MaxHeight='260'
                      Margin='0,2,0,0' Background='White' BorderBrush='#DCDCE6' BorderThickness='1' CornerRadius='9' Padding='3'>
                <ScrollViewer VerticalScrollBarVisibility='Auto'>
                  <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Contained'/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Foreground' Value='#B8B8C4'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
    <Setter Property='ItemContainerStyle'>
      <Setter.Value>
        <Style TargetType='ComboBoxItem'>
          <Setter Property='Padding' Value='8,4'/>
          <Setter Property='FontSize' Value='12'/>
          <Setter Property='Template'>
            <Setter.Value>
              <ControlTemplate TargetType='ComboBoxItem'>
                <Border x:Name='itBd' Background='Transparent' CornerRadius='6' Padding='{TemplateBinding Padding}'>
                  <ContentPresenter/>
                </Border>
                <ControlTemplate.Triggers>
                  <Trigger Property='IsHighlighted' Value='True'>
                    <Setter TargetName='itBd' Property='Background' Value='#EBF4FF'/>
                    <Setter Property='Foreground' Value='#007AFF'/>
                  </Trigger>
                  <Trigger Property='IsSelected' Value='True'>
                    <Setter Property='FontWeight' Value='SemiBold'/>
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
        </Style>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Clean Apple Rounded CheckBox for DataGrid cells -->
  <Style x:Key='AppleCellCheck' TargetType='CheckBox'>
    <Setter Property='HorizontalAlignment' Value='Center'/>
    <Setter Property='VerticalAlignment' Value='Center'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='CheckBox'>
          <Border x:Name='ckBd' Width='17' Height='17' CornerRadius='5' Background='#F6F6FA' BorderBrush='#CFCFD9' BorderThickness='1.2'>
            <Path x:Name='ckMark' Data='M 3.5 8.5 L 6.8 11.8 L 13 4.8' Stroke='White' StrokeThickness='2'
                  StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='ckBd' Property='Background' Value='#007AFF'/>
              <Setter TargetName='ckBd' Property='BorderBrush' Value='#007AFF'/>
              <Setter TargetName='ckMark' Property='Visibility' Value='Visible'/>
            </Trigger>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='ckBd' Property='BorderBrush' Value='#007AFF'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Clean Apple Text Styles for DataGrid Text Columns (zero vertical/horizontal clipping!) -->
  <Style x:Key='AppleCellTextBlock' TargetType='TextBlock'>
    <Setter Property='VerticalAlignment' Value='Center'/>
    <Setter Property='Padding' Value='4,0'/>
    <Setter Property='TextTrimming' Value='CharacterEllipsis'/>
  </Style>
  <Style x:Key='AppleCellTextBox' TargetType='TextBox'>
    <Setter Property='FontFamily' Value='Microsoft YaHei UI, Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Foreground' Value='#1C1C1E'/>
    <Setter Property='Background' Value='White'/>
    <Setter Property='BorderBrush' Value='#007AFF'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Height' Value='28'/>
    <Setter Property='Padding' Value='4,2'/>
    <Setter Property='VerticalContentAlignment' Value='Center'/>
    <Setter Property='VerticalAlignment' Value='Center'/>
  </Style>

  <!-- Clean Apple DataGrid -->
  <Style x:Key='AppleDataGrid' TargetType='DataGrid'>
    <Setter Property='Background' Value='White'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='RowBackground' Value='White'/>
    <Setter Property='AlternatingRowBackground' Value='#FAFAFD'/>
    <Setter Property='GridLinesVisibility' Value='Horizontal'/>
    <Setter Property='HorizontalGridLinesBrush' Value='#EFEFF5'/>
    <Setter Property='RowHeight' Value='36'/>
    <Setter Property='ColumnHeaderHeight' Value='36'/>
    <Setter Property='HeadersVisibility' Value='Column'/>
    <Setter Property='FontFamily' Value='Microsoft YaHei UI, Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Foreground' Value='#1C1C1E'/>
    <Setter Property='SelectionMode' Value='Extended'/>
    <Setter Property='SelectionUnit' Value='FullRow'/>
    <Setter Property='CanUserAddRows' Value='False'/>
    <Setter Property='CanUserDeleteRows' Value='False'/>
    <Setter Property='CanUserReorderColumns' Value='False'/>
    <Setter Property='AutoGenerateColumns' Value='False'/>
    <Setter Property='HorizontalScrollBarVisibility' Value='Auto'/>
    <Setter Property='VerticalScrollBarVisibility' Value='Auto'/>
    <Setter Property='ColumnHeaderStyle'>
      <Setter.Value>
        <Style TargetType='DataGridColumnHeader'>
          <Setter Property='Background' Value='#F4F4F8'/>
          <Setter Property='Foreground' Value='#6E6E78'/>
          <Setter Property='FontWeight' Value='SemiBold'/>
          <Setter Property='FontSize' Value='12'/>
          <Setter Property='Padding' Value='6,0'/>
          <Setter Property='BorderBrush' Value='#E6E6EE'/>
          <Setter Property='BorderThickness' Value='0,0,0,1'/>
          <Setter Property='HorizontalContentAlignment' Value='Left'/>
        </Style>
      </Setter.Value>
    </Setter>
    <Setter Property='CellStyle'>
      <Setter.Value>
        <Style TargetType='DataGridCell'>
          <Setter Property='Padding' Value='4,0'/>
          <Setter Property='BorderThickness' Value='0'/>
          <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
          <Setter Property='Template'>
            <Setter.Value>
              <ControlTemplate TargetType='DataGridCell'>
                <Border Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
                  <ContentPresenter VerticalAlignment='Center'/>
                </Border>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
          <Style.Triggers>
            <Trigger Property='IsSelected' Value='True'>
              <Setter Property='Background' Value='#E6F2FF'/>
              <Setter Property='Foreground' Value='#1C1C1E'/>
            </Trigger>
          </Style.Triggers>
        </Style>
      </Setter.Value>
    </Setter>
  </Style>

</ResourceDictionary>";
            return (ResourceDictionary)XamlReader.Parse(xaml);
        }

        // Crisp 100% Vector Apple SF Symbol Icons
        public static UIElement Icon(string kind, double size, Brush stroke)
        {
            string geom;
            bool fill = false;
            switch (kind)
            {
                case "bolt": geom = "M 13 2 L 4 14 L 11 14 L 9 22 L 20 10 L 13 10 Z"; fill = true; break;
                case "radio": geom = "M 5 11 A 8 8 0 0 1 19 11 M 8 13 A 5 5 0 0 1 16 13 M 12 14 L 12 21 M 8 21 L 16 21"; break;
                case "eq": geom = "M 5 4 L 5 20 M 12 4 L 12 20 M 19 4 L 19 20 M 3 9 L 7 9 M 10 15 L 14 15 M 17 10 L 21 10"; break;
                case "sliders": geom = "M 4 7 L 20 7 M 4 12 L 20 12 M 4 17 L 20 17 M 9 5 L 9 9 M 15 10 L 15 14 M 11 15 L 11 19"; break;
                case "screen": geom = "M 5 3 H 19 A 2 2 0 0 1 21 5 V 19 A 2 2 0 0 1 19 21 H 5 A 2 2 0 0 1 3 19 V 5 A 2 2 0 0 1 5 3 Z M 6 16 L 10 11 L 14 15 L 17 12 L 19 16"; break;
                case "wave": geom = "M 3 12 L 6 12 L 8 6 L 11 18 L 14 4 L 17 16 L 19 12 L 21 12"; break;
                case "play": geom = "M 7 5 L 19 12 L 7 19 Z"; fill = true; break;
                case "refresh": geom = "M 19 12 A 7 7 0 1 1 17 7 M 17 3 V 7 H 13"; break;
                case "search": geom = "M 10.5 4 A 6.5 6.5 0 1 0 10.5 17 A 6.5 6.5 0 1 0 10.5 4 Z M 15.5 15.5 L 20 20"; break;
                case "plus": geom = "M 12 5 V 19 M 5 12 H 19"; break;
                case "trash": geom = "M 5 7 H 19 M 9 7 V 4 H 15 V 7 M 7 7 L 8 20 H 16 L 17 7"; break;
                case "copy": geom = "M 8 8 H 19 V 19 H 8 Z M 5 16 H 4 V 4 H 16 V 5"; break;
                case "up": geom = "M 6 15 L 12 9 L 18 15"; break;
                case "down": geom = "M 6 9 L 12 15 L 18 9"; break;
                case "folder": geom = "M 3 7 H 9 L 11 9 H 21 V 19 H 3 Z"; break;
                case "music": geom = "M 9 17 V 6 L 19 4 V 15 M 7 17 A 2 2 0 1 1 9 17 M 17 15 A 2 2 0 1 1 19 15"; break;
                default: geom = "M 12 4 A 8 8 0 1 0 12 20 A 8 8 0 1 0 12 4 Z"; break;
            }
            var p = new Path
            {
                Data = Geometry.Parse(geom),
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                Stroke = fill ? null : stroke,
                Fill = fill ? stroke : null,
                StrokeThickness = 1.9,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                VerticalAlignment = VerticalAlignment.Center
            };
            return p;
        }

        public static Border Card(string title, UIElement content, Thickness? margin = null, UIElement headerRight = null)
        {
            var outer = new Border
            {
                Background = BrCard,
                BorderBrush = BrBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Margin = margin ?? new Thickness(0),
                Padding = new Thickness(16, 13, 16, 14),
                Effect = SoftCardShadow()
            };
            if (string.IsNullOrEmpty(title) && headerRight == null)
            {
                outer.Child = content;
                return outer;
            }
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 10), LastChildFill = true };
            if (headerRight != null)
            {
                DockPanel.SetDock(headerRight, Dock.Right);
                hdr.Children.Add(headerRight);
            }
            hdr.Children.Add(new TextBlock
            {
                Text = title ?? "",
                FontFamily = UiFont,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrText,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetRow(hdr, 0);
            Grid.SetRow(content, 1);
            g.Children.Add(hdr);
            g.Children.Add(content);
            outer.Child = g;
            return outer;
        }

        public static Button MakeBtn(string text, string styleKey, RoutedEventHandler onClick, string iconKind = null, Thickness? margin = null)
        {
            var b = new Button
            {
                Style = (Style)Application.Current.Resources[styleKey],
                Margin = margin ?? new Thickness(0)
            };
            if (iconKind != null)
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Brush icBr = (styleKey == "BtnSoft") ? BrText : (styleKey == "BtnDangerSoft") ? BrRed : Brushes.White;
                var ic = Icon(iconKind, 13, icBr);
                ((FrameworkElement)ic).Margin = new Thickness(0, 0, string.IsNullOrEmpty(text) ? 0 : 6, 0);
                sp.Children.Add(ic);
                if (!string.IsNullOrEmpty(text))
                    sp.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
                b.Content = sp;
            }
            else b.Content = text;
            if (onClick != null) b.Click += onClick;
            return b;
        }
    }

    // ---- Native macOS Segmented Control ----
    public sealed class WpfSegmented : Border
    {
        private readonly Grid _grid = new Grid();
        private readonly List<Border> _pills = new List<Border>();
        private readonly List<TextBlock> _labels = new List<TextBlock>();
        private int _index;
        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _index; }
            set
            {
                if (value >= 0 && value < _pills.Count && _index != value)
                {
                    _index = value;
                    UpdateVisuals();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public WpfSegmented(params string[] items)
        {
            Background = WpfTheme.BrPill;
            CornerRadius = new CornerRadius(10);
            Padding = new Thickness(3);
            Height = 34;
            Child = _grid;

            for (int i = 0; i < items.Length; i++)
            {
                int idx = i;
                _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var tb = new TextBlock
                {
                    Text = items[i],
                    FontFamily = WpfTheme.UiFont,
                    FontSize = 12.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(12, 0, 12, 0)
                };
                var pill = new Border
                {
                    CornerRadius = new CornerRadius(7.5),
                    Cursor = Cursors.Hand,
                    Child = tb
                };
                pill.MouseLeftButtonDown += (s, e) => SelectedIndex = idx;
                Grid.SetColumn(pill, i);
                _grid.Children.Add(pill);
                _pills.Add(pill);
                _labels.Add(tb);
            }
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            for (int i = 0; i < _pills.Count; i++)
            {
                bool sel = i == _index;
                _pills[i].Background = sel ? Brushes.White : Brushes.Transparent;
                _pills[i].Effect = sel ? WpfTheme.SoftCardShadow() : null;
                _labels[i].Foreground = sel ? WpfTheme.BrText : WpfTheme.BrSub;
                _labels[i].FontWeight = sel ? FontWeights.SemiBold : FontWeights.Normal;
            }
        }
    }

    // ---- Native macOS Sidebar Navigation Item ----
    public sealed class WpfNavItem : Border
    {
        private readonly string _iconKind;
        private readonly TextBlock _label;
        private readonly Border _iconHost;
        private bool _selected;
        public event EventHandler Clicked;

        public bool Selected
        {
            get { return _selected; }
            set { _selected = value; UpdateState(); }
        }

        public WpfNavItem(string iconKind, string text)
        {
            _iconKind = iconKind;
            CornerRadius = new CornerRadius(9);
            Height = 38;
            Margin = new Thickness(0, 2, 0, 2);
            Padding = new Thickness(11, 0, 10, 0);
            Cursor = Cursors.Hand;

            var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _iconHost = new Border { Width = 18, Height = 18, Margin = new Thickness(0, 0, 10, 0) };
            _label = new TextBlock
            {
                Text = text,
                FontFamily = WpfTheme.UiFont,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(_iconHost);
            sp.Children.Add(_label);
            Child = sp;

            MouseEnter += (s, e) => { if (!_selected) Background = new SolidColorBrush(Color.FromArgb(20, 0, 0, 0)); };
            MouseLeave += (s, e) => { if (!_selected) Background = Brushes.Transparent; };
            MouseLeftButtonDown += (s, e) => { if (Clicked != null) Clicked(this, EventArgs.Empty); };
            UpdateState();
        }

        private void UpdateState()
        {
            Background = _selected ? WpfTheme.BrBlue : Brushes.Transparent;
            _label.Foreground = _selected ? Brushes.White : WpfTheme.BrText;
            _label.FontWeight = _selected ? FontWeights.SemiBold : FontWeights.Normal;
            _iconHost.Child = WpfTheme.Icon(_iconKind, 15.5, _selected ? Brushes.White : WpfTheme.BrBlue);
        }
    }

    // ---- GPU-Accelerated 6-Band ±12 dB Apple Equalizer Card ----
    public sealed class WpfEqCard : Border
    {
        public readonly WpfSegmented PresetSeg;
        public readonly Slider[] Sliders = new Slider[6];
        private readonly TextBlock[] _valLabels = new TextBlock[6];
        private readonly Canvas _graph = new Canvas { ClipToBounds = true };
        private readonly TextBlock _lblDsp;
        private readonly Color _accentColor;
        private readonly SolidColorBrush _accentBrush;
        private readonly bool _isTx;
        private bool _updating;
        public event EventHandler Changed;

        public int SelectedPreset { get { return PresetSeg.SelectedIndex; } }

        public WpfEqCard(string title, string subtitle, Color accent, bool isTx)
        {
            _accentColor = accent;
            _accentBrush = new SolidColorBrush(accent); _accentBrush.Freeze();
            _isTx = isTx;

            Background = WpfTheme.BrCard;
            BorderBrush = WpfTheme.BrBorder;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(14);
            Padding = new Thickness(16, 14, 16, 14);
            Effect = WpfTheme.SoftCardShadow();

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Title + Reset
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 5-preset segment
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.15, GridUnitType.Star) }); // Graph
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.35, GridUnitType.Star) }); // 6 Sliders
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // DSP hardware readout

            // Header
            var hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            var btnZero = WpfTheme.MakeBtn("归零", "BtnSoft", (s, e) => SetValues(new sbyte[6], 0));
            btnZero.Padding = new Thickness(10, 4, 10, 4);
            btnZero.FontSize = 11.5;
            DockPanel.SetDock(btnZero, Dock.Right);
            hdr.Children.Add(btnZero);
            var tStack = new StackPanel();
            tStack.Children.Add(new TextBlock { Text = title, FontFamily = WpfTheme.UiFont, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = WpfTheme.BrText });
            tStack.Children.Add(new TextBlock { Text = subtitle, FontFamily = WpfTheme.UiFont, FontSize = 11.5, Foreground = WpfTheme.BrSub, Margin = new Thickness(0, 2, 0, 0) });
            hdr.Children.Add(tStack);
            Grid.SetRow(hdr, 0);
            root.Children.Add(hdr);

            // 5-level unified preset pill (100% matches radio menu)
            PresetSeg = new WpfSegmented(AudioAndImage.EqNames) { Margin = new Thickness(0, 0, 0, 10), Height = 32 };
            PresetSeg.SelectedIndexChanged += OnPresetChanged;
            Grid.SetRow(PresetSeg, 1);
            root.Children.Add(PresetSeg);

            // Dark Liquid Glass Graph
            var graphBox = new Border
            {
                Background = WpfTheme.BrGlass,
                CornerRadius = new CornerRadius(11),
                Margin = new Thickness(0, 0, 0, 12),
                MinHeight = 118,
                Child = _graph
            };
            _graph.SizeChanged += (s, e) => RedrawGraph();
            Grid.SetRow(graphBox, 2);
            root.Children.Add(graphBox);

            // 6 Sliders Grid
            var slGrid = new Grid { Margin = new Thickness(4, 0, 4, 8) };
            slGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            slGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            slGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < 6; i++)
            {
                slGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var lbF = new TextBlock
                {
                    Text = AudioAndImage.EqBandLabels[i],
                    FontFamily = WpfTheme.UiFont,
                    FontSize = 11.5,
                    Foreground = WpfTheme.BrSub,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 4)
                };
                var sl = new Slider
                {
                    Style = (Style)Application.Current.Resources["AppleEqSlider"],
                    Foreground = _accentBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    MinHeight = 110
                };
                var lbV = new TextBlock
                {
                    Text = "0 dB",
                    FontFamily = WpfTheme.MonoFont,
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = _accentBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 0)
                };
                int idx = i;
                sl.ValueChanged += (s, e) =>
                {
                    int v = (int)Math.Round(sl.Value);
                    lbV.Text = (v > 0 ? "+" : "") + v + " dB";
                    if (!_updating)
                    {
                        _updating = true;
                        PresetSeg.SelectedIndex = 4;
                        _updating = false;
                        RedrawGraph();
                        UpdateDspReadout();
                        if (Changed != null) Changed(this, EventArgs.Empty);
                    }
                };
                Grid.SetColumn(lbF, i); Grid.SetRow(lbF, 0);
                Grid.SetColumn(sl, i); Grid.SetRow(sl, 1);
                Grid.SetColumn(lbV, i); Grid.SetRow(lbV, 2);
                slGrid.Children.Add(lbF); slGrid.Children.Add(sl); slGrid.Children.Add(lbV);
                Sliders[i] = sl; _valLabels[i] = lbV;
            }
            Grid.SetRow(slGrid, 3);
            root.Children.Add(slGrid);

            // Hardware DSP live status strip
            var dspBar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(246, 246, 251)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6)
            };
            _lblDsp = new TextBlock
            {
                FontFamily = WpfTheme.UiFont,
                FontSize = 11.5,
                Foreground = WpfTheme.BrSub,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            dspBar.Child = _lblDsp;
            Grid.SetRow(dspBar, 4);
            root.Children.Add(dspBar);

            Child = root;
            UpdateDspReadout();
        }

        private void OnPresetChanged(object sender, EventArgs e)
        {
            if (_updating) return;
            int p = PresetSeg.SelectedIndex;
            if (p >= 0 && p < 4)
            {
                _updating = true;
                for (int i = 0; i < 6; i++)
                {
                    Sliders[i].Value = AudioAndImage.EqPresetCurves[p][i];
                    _valLabels[i].Text = (Sliders[i].Value > 0 ? "+" : "") + (int)Sliders[i].Value + " dB";
                }
                _updating = false;
            }
            RedrawGraph();
            UpdateDspReadout();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        public void SetValues(sbyte[] db, int preset)
        {
            _updating = true;
            PresetSeg.SelectedIndex = (preset >= 0 && preset < 5) ? preset : 0;
            sbyte[] src = (preset >= 0 && preset < 4) ? AudioAndImage.EqPresetCurves[preset] : db;
            for (int i = 0; i < 6; i++)
            {
                int v = (src != null && i < src.Length) ? Math.Max(-12, Math.Min(12, (int)src[i])) : 0;
                Sliders[i].Value = v;
                _valLabels[i].Text = (v > 0 ? "+" : "") + v + " dB";
            }
            _updating = false;
            RedrawGraph();
            UpdateDspReadout();
        }

        public sbyte[] GetDbValues()
        {
            sbyte[] r = new sbyte[6];
            for (int i = 0; i < 6; i++) r[i] = (sbyte)Math.Round(Sliders[i].Value);
            return r;
        }

        private void UpdateDspReadout()
        {
            int p = PresetSeg.SelectedIndex;
            if (p == 0)
            {
                _lblDsp.Text = _isTx
                    ? "硬件映射：原厂标准发话（300Hz高通开 · 3kHz低通开 · 预加重开 · 零频偏改动）"
                    : "硬件映射：原厂标准听感（300Hz高通开 · 3kHz低通开 · FM去加重开 · 尾音干净）";
                return;
            }
            var b = GetDbValues();
            int lo = (b[0] * 3 + b[1]) >> 2;
            int hi = (b[4] + b[5] * 3) >> 2;
            if (!_isTx)
            {
                string hpf = (lo >= 3) ? "300Hz高通旁路(增厚)" : "300Hz高通开";
                string lpf = (hi >= 4 || p == 1 || p == 2) ? "高频通透开放" : (hi <= -4 || p == 3) ? "2.5kHz柔和滚降" : "3kHz标准低通";
                _lblDsp.Text = "硬件映射：" + hpf + " · " + lpf + " · FM去加重强制保持开启";
            }
            else
            {
                string hpf = (lo >= 3) ? "300Hz高通旁路(低沉)" : "300Hz高通开";
                string pre = (hi <= -3 || lo - hi >= 5 || p == 3) ? "预加重关(温润柔和)" : "预加重开(清晰穿透)";
                string lpf = (hi >= 3 || p == 1 || p == 2) ? "高频开放" : (hi <= -4 || p == 3) ? "2.5kHz柔和" : "3kHz标准";
                _lblDsp.Text = "硬件映射：" + hpf + " · " + lpf + " · " + pre;
            }
        }

        private void RedrawGraph()
        {
            _graph.Children.Clear();
            double w = _graph.ActualWidth, h = _graph.ActualHeight;
            if (w < 60 || h < 40) return;
            double midY = h * 0.5;
            var gridBr = new SolidColorBrush(Color.FromRgb(44, 52, 74));

            // Horizontal reference lines (+12, 0, -12)
            double[] ys = { 18, midY, h - 18 };
            string[] tags = { "+12", "  0", "-12" };
            for (int i = 0; i < 3; i++)
            {
                var ln = new Line { X1 = 36, Y1 = ys[i], X2 = w - 14, Y2 = ys[i], Stroke = gridBr, StrokeThickness = i == 1 ? 1.2 : 0.9 };
                if (i != 1) ln.StrokeDashArray = new DoubleCollection { 3, 3 };
                _graph.Children.Add(ln);
                var tb = new TextBlock { Text = tags[i], FontFamily = WpfTheme.MonoFont, FontSize = 10.5, Foreground = new SolidColorBrush(Color.FromRgb(132, 146, 176)) };
                Canvas.SetLeft(tb, 6); Canvas.SetTop(tb, ys[i] - 7);
                _graph.Children.Add(tb);
            }

            Point[] pts = new Point[6];
            for (int i = 0; i < 6; i++)
            {
                double x = 48 + i * ((w - 68) / 5.0);
                double y = midY - (Sliders[i].Value / 12.0) * (midY - 20);
                pts[i] = new Point(x, y);
            }

            // Smooth Catmull-Rom -> Cubic Bezier Path
            var figCurve = new PathFigure { StartPoint = pts[0], IsClosed = false };
            var figFill = new PathFigure { StartPoint = new Point(pts[0].X, midY), IsClosed = true };
            figFill.Segments.Add(new LineSegment(pts[0], true));
            for (int i = 0; i < 5; i++)
            {
                Point p0 = pts[Math.Max(0, i - 1)];
                Point p1 = pts[i];
                Point p2 = pts[i + 1];
                Point p3 = pts[Math.Min(5, i + 2)];
                Point c1 = new Point(p1.X + (p2.X - p0.X) / 6.0, p1.Y + (p2.Y - p0.Y) / 6.0);
                Point c2 = new Point(p2.X - (p3.X - p1.X) / 6.0, p2.Y - (p3.Y - p1.Y) / 6.0);
                figCurve.Segments.Add(new BezierSegment(c1, c2, p2, true));
                figFill.Segments.Add(new BezierSegment(c1, c2, p2, true));
            }
            figFill.Segments.Add(new LineSegment(new Point(pts[5].X, midY), true));

            var fillGeo = new PathGeometry(); fillGeo.Figures.Add(figFill);
            var fillPath = new Path
            {
                Data = fillGeo,
                Fill = new SolidColorBrush(Color.FromArgb(46, _accentColor.R, _accentColor.G, _accentColor.B))
            };
            _graph.Children.Add(fillPath);

            var curveGeo = new PathGeometry(); curveGeo.Figures.Add(figCurve);
            var glowPath = new Path
            {
                Data = curveGeo,
                Stroke = new SolidColorBrush(Color.FromArgb(80, _accentColor.R, _accentColor.G, _accentColor.B)),
                StrokeThickness = 5.5
            };
            var mainPath = new Path
            {
                Data = curveGeo,
                Stroke = _accentBrush,
                StrokeThickness = 2.5
            };
            _graph.Children.Add(glowPath);
            _graph.Children.Add(mainPath);

            foreach (var pt in pts)
            {
                var dot = new Ellipse { Width = 9, Height = 9, Fill = Brushes.White, Stroke = _accentBrush, StrokeThickness = 2.2 };
                Canvas.SetLeft(dot, pt.X - 4.5); Canvas.SetTop(dot, pt.Y - 4.5);
                _graph.Children.Add(dot);
            }
        }
    }

    // ---- GPU-Accelerated Waveform Trimmer for 3-Voice Roger Beep ----
    public sealed class WpfWaveformTrimmer : Border
    {
        private readonly Canvas _canvas = new Canvas { ClipToBounds = true };
        private float[] _samples;
        public double StartSec { get; private set; }
        public double EndSec { get; private set; }
        public double SampleRate = 8000.0;
        public double MaxSliceSec = 2.4;
        public string EmptyHint = "上传 WAV / MP3 后在此拖动紫线截取 0.2s ~ 2.4s 精华片段（或直接导入 .mid 乐曲）";
        public double TotalSec { get { return _samples == null ? 0 : _samples.Length / SampleRate; } }
        private int _dragMode;
        private double _dragAnchor;
        public event EventHandler RangeChanged;

        public WpfWaveformTrimmer()
        {
            Background = WpfTheme.BrGlass;
            CornerRadius = new CornerRadius(10);
            Height = 76;
            Cursor = Cursors.Hand;
            Child = _canvas;
            _canvas.SizeChanged += (s, e) => Redraw();
            MouseLeftButtonDown += OnDown;
            MouseMove += OnMove;
            MouseLeftButtonUp += OnUp;
        }

        public void SetAudio(float[] mono8k)
        {
            _samples = mono8k;
            StartSec = 0;
            EndSec = Math.Min(TotalSec, MaxSliceSec);
            Redraw();
            if (RangeChanged != null) RangeChanged(this, EventArgs.Empty);
        }

        private double SecToX(double sec) { return TotalSec <= 0 ? 0 : (sec / TotalSec) * Math.Max(1, _canvas.ActualWidth - 16) + 8; }
        private double XToSec(double x) { return TotalSec <= 0 ? 0 : Math.Max(0, Math.Min(TotalSec, (x - 8.0) / Math.Max(1, _canvas.ActualWidth - 16) * TotalSec)); }

        private void OnDown(object sender, MouseButtonEventArgs e)
        {
            if (_samples == null || TotalSec <= 0) return;
            double x = e.GetPosition(_canvas).X;
            double x0 = SecToX(StartSec), x1 = SecToX(EndSec);
            if (Math.Abs(x - x0) <= 10) _dragMode = 1;
            else if (Math.Abs(x - x1) <= 10) _dragMode = 2;
            else if (x > x0 && x < x1) { _dragMode = 3; _dragAnchor = XToSec(x) - StartSec; }
            else
            {
                double t = XToSec(x), len = Math.Min(MaxSliceSec, Math.Max(0.3, EndSec - StartSec));
                StartSec = Math.Max(0, Math.Min(TotalSec - 0.15, t - len / 2));
                EndSec = Math.Min(TotalSec, StartSec + len);
                Redraw();
                if (RangeChanged != null) RangeChanged(this, EventArgs.Empty);
                return;
            }
            CaptureMouse();
        }

        private void OnMove(object sender, MouseEventArgs e)
        {
            if (_dragMode == 0 || _samples == null) return;
            double t = XToSec(e.GetPosition(_canvas).X);
            if (_dragMode == 1) { StartSec = Math.Max(0, Math.Min(EndSec - 0.15, t)); if (EndSec - StartSec > MaxSliceSec) EndSec = StartSec + MaxSliceSec; }
            else if (_dragMode == 2) { EndSec = Math.Min(TotalSec, Math.Max(StartSec + 0.15, t)); if (EndSec - StartSec > MaxSliceSec) StartSec = EndSec - MaxSliceSec; }
            else if (_dragMode == 3) { double len = EndSec - StartSec; StartSec = Math.Max(0, Math.Min(TotalSec - len, t - _dragAnchor)); EndSec = StartSec + len; }
            Redraw();
        }

        private void OnUp(object sender, MouseButtonEventArgs e)
        {
            if (_dragMode != 0)
            {
                _dragMode = 0;
                ReleaseMouseCapture();
                if (RangeChanged != null) RangeChanged(this, EventArgs.Empty);
            }
        }

        private void Redraw()
        {
            _canvas.Children.Clear();
            double w = _canvas.ActualWidth, h = _canvas.ActualHeight;
            if (w < 40 || h < 20) return;

            if (_samples == null || _samples.Length == 0)
            {
                var tb = new TextBlock
                {
                    Text = EmptyHint,
                    FontFamily = WpfTheme.UiFont,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(145, 156, 185)),
                    TextAlignment = TextAlignment.Center,
                    Width = w
                };
                Canvas.SetTop(tb, (h - 18) / 2);
                _canvas.Children.Add(tb);
                return;
            }

            double x0 = SecToX(StartSec), x1 = SecToX(EndSec);
            var selRect = new Rectangle
            {
                Width = Math.Max(2, x1 - x0),
                Height = h - 8,
                Fill = new SolidColorBrush(Color.FromArgb(56, 124, 77, 255)),
                RadiusX = 4, RadiusY = 4
            };
            Canvas.SetLeft(selRect, x0); Canvas.SetTop(selRect, 4);
            _canvas.Children.Add(selRect);

            int bars = Math.Max(1, (int)(w - 16) / 2);
            int step = Math.Max(1, _samples.Length / bars);
            double midY = h * 0.5;
            var geomIn = new StreamGeometry();
            var geomOut = new StreamGeometry();
            using (var ctxIn = geomIn.Open())
            using (var ctxOut = geomOut.Open())
            {
                for (int i = 0; i < bars; i++)
                {
                    float pk = 0; int s = i * step;
                    for (int k = 0; k < step && s + k < _samples.Length; k++)
                    {
                        float a = Math.Abs(_samples[s + k]);
                        if (a > pk) pk = a;
                    }
                    double x = 8 + i * 2.0;
                    double bh = Math.Max(2.0, pk * (h - 16));
                    var ctx = (x >= x0 && x <= x1) ? ctxIn : ctxOut;
                    ctx.BeginFigure(new Point(x, midY - bh * 0.5), false, false);
                    ctx.LineTo(new Point(x, midY + bh * 0.5), true, false);
                }
            }
            geomIn.Freeze(); geomOut.Freeze();
            _canvas.Children.Add(new Path { Data = geomOut, Stroke = new SolidColorBrush(Color.FromRgb(86, 98, 126)), StrokeThickness = 1.2 });
            _canvas.Children.Add(new Path { Data = geomIn, Stroke = WpfTheme.BrCyan, StrokeThickness = 1.3 });

            _canvas.Children.Add(new Line { X1 = x0, Y1 = 3, X2 = x0, Y2 = h - 3, Stroke = WpfTheme.BrViolet, StrokeThickness = 2.6 });
            _canvas.Children.Add(new Line { X1 = x1, Y1 = 3, X2 = x1, Y2 = h - 3, Stroke = WpfTheme.BrViolet, StrokeThickness = 2.6 });
        }
    }
}
