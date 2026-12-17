using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ScreenLine
{
    internal static class NoteUi
    {
        internal static SolidColorBrush Brush(string value)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(value);
        }

        static readonly Style buttonStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
  <Setter Property='FontFamily' Value='Microsoft YaHei UI'/><Setter Property='FontSize' Value='13'/>
  <Setter Property='Foreground' Value='#49463F'/><Setter Property='Background' Value='#F1EEE7'/>
  <Setter Property='BorderBrush' Value='#E8E2D7'/><Setter Property='BorderThickness' Value='1'/>
  <Setter Property='Padding' Value='11,6'/><Setter Property='Margin' Value='2'/><Setter Property='MinWidth' Value='30'/><Setter Property='MinHeight' Value='30'/>
  <Setter Property='Cursor' Value='Hand'/><Setter Property='Focusable' Value='True'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
    <Grid>
    <Border x:Name='Surface' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='8'>
      <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/>
    </Border>
    <Border x:Name='Focus' Margin='-2' CornerRadius='10' BorderThickness='2' BorderBrush='#394B29' IsHitTestVisible='False' Visibility='Collapsed'/>
    </Grid>
    <ControlTemplate.Triggers>
      <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Surface' Property='Background' Value='#E8E3D8'/><Setter TargetName='Surface' Property='BorderBrush' Value='#DDD5C6'/></Trigger>
      <Trigger Property='IsPressed' Value='True'><Setter TargetName='Surface' Property='Background' Value='#DCD4C5'/></Trigger>
      <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Focus' Property='Visibility' Value='Visible'/></Trigger>
      <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Surface' Property='Opacity' Value='0.56'/></Trigger>
      <Trigger Property='Tag' Value='captionClose'><Setter Property='Background' Value='Transparent'/><Setter Property='BorderBrush' Value='Transparent'/></Trigger>
      <MultiTrigger><MultiTrigger.Conditions><Condition Property='Tag' Value='captionClose'/><Condition Property='IsMouseOver' Value='True'/></MultiTrigger.Conditions><Setter TargetName='Surface' Property='Background' Value='#F4D5CA'/><Setter TargetName='Surface' Property='BorderBrush' Value='Transparent'/></MultiTrigger>
      <MultiTrigger><MultiTrigger.Conditions><Condition Property='Tag' Value='captionClose'/><Condition Property='IsPressed' Value='True'/></MultiTrigger.Conditions><Setter TargetName='Surface' Property='Background' Value='#E8BBAE'/></MultiTrigger>
      <Trigger Property='Tag' Value='primary'><Setter Property='Background' Value='#596148'/><Setter Property='BorderBrush' Value='#596148'/><Setter Property='Foreground' Value='#FFFDF7'/><Setter Property='FontWeight' Value='SemiBold'/></Trigger>
      <MultiTrigger><MultiTrigger.Conditions><Condition Property='Tag' Value='primary'/><Condition Property='IsMouseOver' Value='True'/></MultiTrigger.Conditions><Setter TargetName='Surface' Property='Background' Value='#495239'/><Setter TargetName='Surface' Property='BorderBrush' Value='#495239'/></MultiTrigger>
      <Trigger Property='Tag' Value='quiet'><Setter Property='Background' Value='Transparent'/><Setter Property='BorderBrush' Value='Transparent'/><Setter Property='Padding' Value='8,5'/></Trigger>
      <MultiTrigger><MultiTrigger.Conditions><Condition Property='Tag' Value='quiet'/><Condition Property='IsMouseOver' Value='True'/></MultiTrigger.Conditions><Setter TargetName='Surface' Property='Background' Value='#ECE7DD'/><Setter TargetName='Surface' Property='BorderBrush' Value='Transparent'/></MultiTrigger>
      <MultiTrigger><MultiTrigger.Conditions><Condition Property='Tag' Value='primary'/><Condition Property='IsPressed' Value='True'/></MultiTrigger.Conditions><Setter TargetName='Surface' Property='Background' Value='#343D29'/></MultiTrigger>
      <MultiTrigger><MultiTrigger.Conditions><Condition Property='Tag' Value='quiet'/><Condition Property='IsPressed' Value='True'/></MultiTrigger.Conditions><Setter TargetName='Surface' Property='Background' Value='#DCD5C5'/></MultiTrigger>
      <Trigger Property='Tag' Value='selected'><Setter Property='Foreground' Value='#364326'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='Background' Value='#E1E8D6'/><Setter Property='BorderBrush' Value='#D3DDC6'/></Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
</Style>");
        public static Button Button(string label, Action action, string variant = null) { var b = new Button { Content = label, Style = buttonStyle, Tag = variant }; b.Click += delegate { action(); }; return b; }
        static readonly Style menuItemStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='MenuItem'>
 <Setter Property='FontFamily' Value='Microsoft YaHei UI'/><Setter Property='FontSize' Value='13'/><Setter Property='Foreground' Value='#49463F'/><Setter Property='Padding' Value='14,9'/><Setter Property='Margin' Value='3,2'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'><Border x:Name='Surface' Background='Transparent' CornerRadius='7' Padding='{TemplateBinding Padding}'><ContentPresenter ContentSource='Header' RecognizesAccessKey='True'/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Surface' Property='Background' Value='#F1EEE7'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
</Style>");
        static readonly Style menuStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ContextMenu'><Setter Property='Background' Value='#FFFCF7'/><Setter Property='BorderBrush' Value='#E8E2D7'/><Setter Property='BorderThickness' Value='1'/><Setter Property='Padding' Value='4'/><Setter Property='HasDropShadow' Value='True'/></Style>");
        static readonly Style listItemStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ListBoxItem'><Setter Property='Padding' Value='12,6'/><Setter Property='Margin' Value='3,2'/><Setter Property='Foreground' Value='#49463F'/><Setter Property='Background' Value='Transparent'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'><Border x:Name='Surface' Background='{TemplateBinding Background}' CornerRadius='8' BorderBrush='Transparent' BorderThickness='1' Padding='{TemplateBinding Padding}'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Surface' Property='Background' Value='#F0EDE4'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Surface' Property='BorderBrush' Value='#536740'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='Surface' Property='Background' Value='#E6EDDB'/><Setter Property='Foreground' Value='#3F4935'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        static readonly Style textBoxStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='TextBox'><Setter Property='FontFamily' Value='Microsoft YaHei UI'/><Setter Property='FontSize' Value='13'/><Setter Property='Foreground' Value='#49463F'/><Setter Property='Background' Value='#FFFCF7'/><Setter Property='BorderBrush' Value='#E8E2D7'/><Setter Property='BorderThickness' Value='1'/><Setter Property='Padding' Value='10,8'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border x:Name='Surface' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='8'><ScrollViewer x:Name='PART_ContentHost' /></Border><ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Surface' Property='BorderBrush' Value='#50623A'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        static readonly DataTemplate noteRowTemplate = (DataTemplate)System.Windows.Markup.XamlReader.Parse(@"
<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <DockPanel>
    <Border DockPanel.Dock='Left' Width='6' Margin='0,2,12,2' CornerRadius='3' Background='{Binding PaperColor}'/>
    <Border DockPanel.Dock='Right' Margin='12,0,0,0' CornerRadius='6' Background='#36FFFFFF' VerticalAlignment='Top' Padding='7,3'>
      <TextBlock Text='{Binding Location}' FontSize='12' Foreground='#4B5A3A'/>
    </Border>
    <StackPanel>
      <TextBlock Text='{Binding Preview}' TextWrapping='Wrap' TextTrimming='CharacterEllipsis' LineHeight='21' LineStackingStrategy='BlockLineHeight' MaxHeight='42' FontSize='14' Foreground='#38352F'/>
      <TextBlock Text='{Binding ModifiedLocal, StringFormat={}{0:yyyy-MM-dd HH:mm}}' Margin='0,3,0,0' FontSize='12' Foreground='#655F55'/>
    </StackPanel>
 </DockPanel>
</DataTemplate>");
        public static ContextMenu ContextMenu() { var m = new ContextMenu { Style = menuStyle, ItemContainerStyle = menuItemStyle }; return m; }
        public static Style ListItemStyle { get { return listItemStyle; } }
        public static Style TextBoxStyle { get { return textBoxStyle; } }
        public static DataTemplate NoteRowTemplate { get { return noteRowTemplate; } }
        public static void Delete(Window owner, StickyNoteCollection notes, StickyNote[] selected)
        {
            if (selected.Length == 0) return;
            if (MessageBox.Show(owner, "确定删除选中的 " + selected.Length + " 条便签？", "删除便签",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            try { notes.DeleteMany(selected); } catch (Exception e) { MessageBox.Show(owner, "删除失败：" + e.Message); }
        }
        public static void Danger(MenuItem item) { item.Foreground = new SolidColorBrush(Color.FromRgb(153, 74, 59)); }
        public static TextBox Editor(string value)
        {
            var editor = new TextBox { FontFamily = new FontFamily("Microsoft YaHei UI"), Text = value ?? "", AcceptsReturn = true, AcceptsTab = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontSize = 16, Padding = new Thickness(14), BorderThickness = new Thickness(0), Background = Brushes.Transparent, Foreground = NotePaper.Ink };
            System.Windows.Automation.AutomationProperties.SetName(editor,"便签正文");
            editor.PreviewKeyDown += delegate(object sender, System.Windows.Input.KeyEventArgs e) {
                if (e.Key==System.Windows.Input.Key.Tab && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control)!=0)
                {
                    editor.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next));
                    e.Handled=true;
                }
            };
            return editor;
        }
        public static void Style(Window w, string title, double width, double height) { w.MinWidth = 340; w.MinHeight = 280; w.Title = title; w.Width = width; w.Height = height; w.WindowStartupLocation = WindowStartupLocation.CenterScreen; w.Background = new SolidColorBrush(Color.FromRgb(250, 248, 242)); w.FontFamily = new FontFamily("Microsoft YaHei UI"); w.UseLayoutRounding=true; }
    }
}
