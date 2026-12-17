using System.Windows;
using System.Windows.Markup;

namespace RealHoliday.App;

/// <summary>
/// Шаблоны стандартных элементов в духе остального окна: выпадающий список, кнопки, полоса прокрутки, подсказка.
/// XAML разбирается при запуске (XamlReader), поэтому проект не требует XAML-компиляции и собирается в Linux.
/// Цвета берутся из ресурсов «Rh.*», которые задаёт <see cref="Palette.ApplyTo"/> при смене темы.
/// </summary>
internal static class Styles
{
    public const string AccentButton = "Rh.AccentButton";
    public const string FlatButton = "Rh.FlatButton";
    public const string SelectableText = "Rh.SelectableText";
    public const string Toggle = "Rh.Toggle";
    public const string Segment = "Rh.Segment";
    public const string Input = "Rh.Input";
    public const string OutlineButton = "Rh.OutlineButton";

    public static void Load(Application app) =>
        app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Xaml));

    private const string Xaml = """
        <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

          <!-- Тонкая полоса прокрутки без стрелок. -->
          <Style x:Key="Rh.ScrollThumbStyle" TargetType="Thumb">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="Thumb">
                  <Border x:Name="b" CornerRadius="3" Background="{DynamicResource Rh.ScrollThumb}"/>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                      <Setter TargetName="b" Property="Background" Value="{DynamicResource Rh.ScrollThumbHover}"/>
                    </Trigger>
                    <Trigger Property="IsDragging" Value="True">
                      <Setter TargetName="b" Property="Background" Value="{DynamicResource Rh.ScrollThumbHover}"/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>
          <Style x:Key="Rh.ScrollPage" TargetType="RepeatButton">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="Focusable" Value="False"/>
            <Setter Property="IsTabStop" Value="False"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="RepeatButton">
                  <Border Background="Transparent"/>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>
          <Style TargetType="ScrollBar">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="Width" Value="10"/>
            <Setter Property="MinWidth" Value="10"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="ScrollBar">
                  <Track x:Name="PART_Track" IsDirectionReversed="True" Margin="2,4">
                    <Track.DecreaseRepeatButton>
                      <RepeatButton Style="{StaticResource Rh.ScrollPage}" Command="ScrollBar.PageUpCommand"/>
                    </Track.DecreaseRepeatButton>
                    <Track.Thumb>
                      <Thumb Style="{StaticResource Rh.ScrollThumbStyle}"/>
                    </Track.Thumb>
                    <Track.IncreaseRepeatButton>
                      <RepeatButton Style="{StaticResource Rh.ScrollPage}" Command="ScrollBar.PageDownCommand"/>
                    </Track.IncreaseRepeatButton>
                  </Track>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
            <Style.Triggers>
              <Trigger Property="Orientation" Value="Horizontal">
                <Setter Property="Width" Value="Auto"/>
                <Setter Property="MinWidth" Value="0"/>
                <Setter Property="Height" Value="10"/>
                <Setter Property="Template">
                  <Setter.Value>
                    <ControlTemplate TargetType="ScrollBar">
                      <Track x:Name="PART_Track" Margin="4,2">
                        <Track.DecreaseRepeatButton>
                          <RepeatButton Style="{StaticResource Rh.ScrollPage}" Command="ScrollBar.PageLeftCommand"/>
                        </Track.DecreaseRepeatButton>
                        <Track.Thumb>
                          <Thumb Style="{StaticResource Rh.ScrollThumbStyle}"/>
                        </Track.Thumb>
                        <Track.IncreaseRepeatButton>
                          <RepeatButton Style="{StaticResource Rh.ScrollPage}" Command="ScrollBar.PageRightCommand"/>
                        </Track.IncreaseRepeatButton>
                      </Track>
                    </ControlTemplate>
                  </Setter.Value>
                </Setter>
              </Trigger>
            </Style.Triggers>
          </Style>

          <!-- Выпадающий список периода. -->
          <Style TargetType="ComboBoxItem">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="Foreground" Value="{DynamicResource Rh.Text}"/>
            <Setter Property="Padding" Value="10,5"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="ComboBoxItem">
                  <Border x:Name="b" Margin="3,1" CornerRadius="5" Padding="{TemplateBinding Padding}" Background="Transparent">
                    <ContentPresenter/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsHighlighted" Value="True">
                      <Setter TargetName="b" Property="Background" Value="{DynamicResource Rh.Hover}"/>
                    </Trigger>
                    <Trigger Property="IsSelected" Value="True">
                      <Setter Property="FontWeight" Value="SemiBold"/>
                      <Setter Property="Foreground" Value="{DynamicResource Rh.Accent}"/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>
          <Style TargetType="ComboBox">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="Foreground" Value="{DynamicResource Rh.Text}"/>
            <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
            <Setter Property="SnapsToDevicePixels" Value="True"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="ComboBox">
                  <Grid>
                    <ToggleButton Focusable="False" ClickMode="Press"
                                  IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
                      <ToggleButton.Template>
                        <ControlTemplate TargetType="ToggleButton">
                          <Border x:Name="bd" CornerRadius="6" BorderThickness="1"
                                  Background="{DynamicResource Rh.Card}" BorderBrush="{DynamicResource Rh.Border}">
                            <Path HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,1,11,0"
                                  Data="M0,0 L4,4 L8,0" Stroke="{DynamicResource Rh.Secondary}" StrokeThickness="1.5"
                                  StrokeStartLineCap="Round" StrokeEndLineCap="Round" StrokeLineJoin="Round"/>
                          </Border>
                          <ControlTemplate.Triggers>
                            <Trigger Property="IsMouseOver" Value="True">
                              <Setter TargetName="bd" Property="BorderBrush" Value="{DynamicResource Rh.Accent}"/>
                            </Trigger>
                            <Trigger Property="IsChecked" Value="True">
                              <Setter TargetName="bd" Property="BorderBrush" Value="{DynamicResource Rh.Accent}"/>
                            </Trigger>
                          </ControlTemplate.Triggers>
                        </ControlTemplate>
                      </ToggleButton.Template>
                    </ToggleButton>
                    <ContentPresenter IsHitTestVisible="False" Margin="10,4,30,5" VerticalAlignment="Center"
                                      Content="{TemplateBinding SelectionBoxItem}"
                                      ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"/>
                    <Popup x:Name="PART_Popup" Placement="Bottom" AllowsTransparency="True" Focusable="False" PopupAnimation="Fade"
                           IsOpen="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
                      <!-- Тень — отдельным слоем: эффект на рамке со списком размыл бы текст. -->
                      <Grid Margin="0,4,10,10" MinWidth="{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}">
                        <Border CornerRadius="8" Background="{DynamicResource Rh.Card}">
                          <Border.Effect>
                            <DropShadowEffect BlurRadius="10" ShadowDepth="2" Opacity="0.18"/>
                          </Border.Effect>
                        </Border>
                        <Border Padding="0,3" CornerRadius="8" BorderThickness="1"
                                Background="{DynamicResource Rh.Card}" BorderBrush="{DynamicResource Rh.Border}">
                          <ScrollViewer HorizontalScrollBarVisibility="Disabled" VerticalScrollBarVisibility="Auto">
                            <ItemsPresenter KeyboardNavigation.DirectionalNavigation="Contained"/>
                          </ScrollViewer>
                        </Border>
                      </Grid>
                    </Popup>
                  </Grid>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <!-- Кнопка «ОК»: скруглённая, в цвете акцента. Тень рисуется отдельно, чтобы текст оставался чётким. -->
          <Style x:Key="Rh.AccentButton" TargetType="Button">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="Foreground" Value="White"/>
            <Setter Property="Background" Value="{DynamicResource Rh.Button}"/>
            <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="Button">
                  <Border x:Name="bd" CornerRadius="10" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}">
                    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                      <Setter TargetName="bd" Property="Background" Value="{DynamicResource Rh.ButtonHover}"/>
                    </Trigger>
                    <Trigger Property="IsPressed" Value="True">
                      <Setter TargetName="bd" Property="Background" Value="{DynamicResource Rh.ButtonPressed}"/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <!-- Плоская кнопка: «✕» в уведомлении. -->
          <Style x:Key="Rh.FlatButton" TargetType="Button">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="Background" Value="Transparent"/>
            <Setter Property="Foreground" Value="{DynamicResource Rh.Secondary}"/>
            <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="Button">
                  <Border x:Name="bd" CornerRadius="6" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}">
                    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                      <Setter TargetName="bd" Property="Background" Value="{DynamicResource Rh.Hover}"/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <!-- Текст, который можно выделить и скопировать, но выглядящий как обычный текст.
               AdornerDecorator вместо ScrollViewer: колесо мыши прокручивает весь список, а не застревает в строке. -->
          <Style x:Key="Rh.SelectableText" TargetType="TextBox">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="IsReadOnly" Value="True"/>
            <Setter Property="IsReadOnlyCaretVisible" Value="False"/>
            <Setter Property="Background" Value="Transparent"/>
            <Setter Property="BorderThickness" Value="0"/>
            <Setter Property="TextWrapping" Value="Wrap"/>
            <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
            <Setter Property="SelectionBrush" Value="{DynamicResource Rh.Accent}"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="TextBox">
                  <AdornerDecorator x:Name="PART_ContentHost" Margin="-2,0"/>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <!-- Окно настроек: переключатель «вкл/выкл». -->
          <Style x:Key="Rh.Toggle" TargetType="CheckBox">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="CheckBox">
                  <Border x:Name="track" Width="40" Height="22" CornerRadius="11" Background="{DynamicResource Rh.ScrollThumb}">
                    <Ellipse x:Name="knob" Width="16" Height="16" Fill="White" HorizontalAlignment="Left" Margin="3,0"/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsChecked" Value="True">
                      <Setter TargetName="track" Property="Background" Value="{DynamicResource Rh.Button}"/>
                      <Setter TargetName="knob" Property="HorizontalAlignment" Value="Right"/>
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                      <Setter TargetName="track" Property="Opacity" Value="0.5"/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <!-- Окно настроек: сегмент выбора темы. -->
          <Style x:Key="Rh.Segment" TargetType="RadioButton">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
            <Setter Property="Foreground" Value="{DynamicResource Rh.Secondary}"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="RadioButton">
                  <Border x:Name="bd" CornerRadius="6" Padding="11,4" Background="Transparent" BorderThickness="1" BorderBrush="Transparent">
                    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                      <Setter Property="Foreground" Value="{DynamicResource Rh.Text}"/>
                    </Trigger>
                    <Trigger Property="IsChecked" Value="True">
                      <Setter TargetName="bd" Property="Background" Value="{DynamicResource Rh.Card}"/>
                      <Setter TargetName="bd" Property="BorderBrush" Value="{DynamicResource Rh.Border}"/>
                      <Setter Property="Foreground" Value="{DynamicResource Rh.Text}"/>
                      <Setter Property="FontWeight" Value="SemiBold"/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <!-- Окно настроек: поле ввода (время уведомления). -->
          <Style x:Key="Rh.Input" TargetType="TextBox">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
            <Setter Property="Foreground" Value="{DynamicResource Rh.Text}"/>
            <Setter Property="CaretBrush" Value="{DynamicResource Rh.Text}"/>
            <Setter Property="SelectionBrush" Value="{DynamicResource Rh.Accent}"/>
            <Setter Property="Background" Value="{DynamicResource Rh.Card}"/>
            <Setter Property="BorderBrush" Value="{DynamicResource Rh.Border}"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="TextBox">
                  <Border x:Name="bd" CornerRadius="8" BorderThickness="1" Padding="8,4"
                          Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}">
                    <ScrollViewer x:Name="PART_ContentHost" VerticalAlignment="Center"
                                  HorizontalScrollBarVisibility="Hidden" VerticalScrollBarVisibility="Hidden"/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsKeyboardFocusWithin" Value="True">
                      <Setter TargetName="bd" Property="BorderBrush" Value="{DynamicResource Rh.Accent}"/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <!-- Окно настроек: обычная кнопка с рамкой («Добавить файл…», «−» и «+» у шрифта). -->
          <Style x:Key="Rh.OutlineButton" TargetType="Button">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
            <Setter Property="Foreground" Value="{DynamicResource Rh.Text}"/>
            <Setter Property="Background" Value="{DynamicResource Rh.Card}"/>
            <Setter Property="Padding" Value="12,5"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="Button">
                  <Border x:Name="bd" CornerRadius="8" BorderThickness="1" Padding="{TemplateBinding Padding}"
                          Background="{TemplateBinding Background}" BorderBrush="{DynamicResource Rh.Border}">
                    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                      <Setter TargetName="bd" Property="Background" Value="{DynamicResource Rh.Hover}"/>
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                      <Setter TargetName="bd" Property="Opacity" Value="0.4"/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <Style TargetType="ToolTip">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="HasDropShadow" Value="True"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="ToolTip">
                  <Grid Margin="0,0,6,6">
                    <Border CornerRadius="6" Background="{DynamicResource Rh.Card}">
                      <Border.Effect>
                        <DropShadowEffect BlurRadius="8" ShadowDepth="1" Opacity="0.15"/>
                      </Border.Effect>
                    </Border>
                    <Border Padding="9,5" CornerRadius="6" BorderThickness="1"
                            Background="{DynamicResource Rh.Card}" BorderBrush="{DynamicResource Rh.Border}">
                      <ContentPresenter TextElement.Foreground="{DynamicResource Rh.Text}" TextElement.FontSize="12"/>
                    </Border>
                  </Grid>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>
        </ResourceDictionary>
        """;
}
