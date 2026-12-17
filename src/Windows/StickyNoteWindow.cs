using System;
using System.Windows;
using System.Windows.Controls;

namespace ScreenLine
{
    internal sealed class StickyNoteWindow : NoteWritingWindow
    {
        public StickyNoteWindow(StickyNoteCollection n, StickyNote item) : base(n,item,false)
        {
            NoteUi.Style(this,"编辑便签",440,420);
            var root=new DockPanel { Margin=new Thickness(18,10,18,14) };
            var header=NoteChrome.Heading(this,String.IsNullOrEmpty(item.Content)?"新建便签":"编辑便签",NotePaper.Background(item.ColorIndex));
            DockPanel.SetDock(header,Dock.Top);
            root.Children.Add(header);
            var footer=new DockPanel { Margin=new Thickness(2,12,0,0) };
            var done=NoteUi.Button("完成",Close,"primary");
            done.ToolTip="保存并关闭 (Ctrl+Enter)";
            done.MinWidth=68;
            DockPanel.SetDock(done,Dock.Right);
            footer.Children.Add(done);
            footer.Children.Add(feedback);
            DockPanel.SetDock(footer,Dock.Bottom);
            root.Children.Add(footer);
            root.Children.Add(Paper());
            Content=root;
            Loaded+=delegate { text.Focus(); text.CaretIndex=0; text.ScrollToHome(); };
        }
    }
}
