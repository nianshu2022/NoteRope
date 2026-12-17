using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ScreenLine
{
    internal abstract class NoteWritingWindow : Window
    {
        protected readonly StickyNoteCollection notes;
        protected readonly StickyNote note;
        protected readonly TextBox text;
        protected readonly TextBlock status = new TextBlock { VerticalAlignment=VerticalAlignment.Center, TextWrapping=TextWrapping.Wrap };
        protected readonly Button retry;
        protected readonly DockPanel feedback = new DockPanel();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(350) };
        readonly bool pinned;
        bool dirty;

        protected NoteWritingWindow(StickyNoteCollection collection, StickyNote item, bool desktop)
        {
            notes=collection; note=item; pinned=desktop;
            text=NoteUi.Editor(item.Content);
            retry=NoteUi.Button("重试",delegate { TrySave(); },"quiet");
            DockPanel.SetDock(retry,Dock.Right);
            feedback.Children.Add(retry);
            feedback.Children.Add(status);
            SetStatus("自动保存",null);
            text.TextChanged+=delegate {
                dirty=true;
                SetStatus("保存中…",null);
                timer.Stop(); timer.Start();
            };
            timer.Tick+=delegate { TrySave(); };
            Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e) { if(!TrySave()) e.Cancel=true; };
            Closed+=delegate { timer.Stop(); };
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e) {
                if (Keyboard.Modifiers!=ModifierKeys.Control) return;
                if (e.Key==Key.S) { TrySave(); e.Handled=true; }
                else if (!pinned && e.Key==Key.Enter) { Close(); e.Handled=true; }
            };
        }

        void SetStatus(string message, Exception error)
        {
            status.Text=message;
            status.ToolTip=error==null ? null : error.Message;
            status.Foreground=NoteUi.Brush(error==null ? "#665F52" : "#8C3226");
            retry.Visibility=error==null ? Visibility.Collapsed : Visibility.Visible;
            feedback.Visibility=pinned && error==null ? Visibility.Collapsed : Visibility.Visible;
        }

        internal void FocusNote()
        {
            if (WindowState==WindowState.Minimized) WindowState=WindowState.Normal;
            Activate();
            text.Focus();
        }

        internal bool TrySave()
        {
            timer.Stop();
            if (!dirty) return true;
            try
            {
                notes.UpdateContent(note,text.Text);
                dirty=false;
                SetStatus("已保存",null);
                return true;
            }
            catch (Exception error)
            {
                SetStatus("保存失败，草稿已保留",error);
                if (WindowState==WindowState.Minimized) WindowState=WindowState.Normal;
                Activate();
                return false;
            }
        }

        internal void CloseDeleted() { timer.Stop(); dirty=false; Close(); }

        protected Border Paper()
        {
            return new Border { Background=NotePaper.Wash(note.ColorIndex), BorderBrush=NoteUi.Brush("#EBE6DB"),
                BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(11), Padding=new Thickness(3), Child=text };
        }
    }
}
