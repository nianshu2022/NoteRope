using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ScreenLine
{
    internal sealed class PinnedNoteWindow : NoteWritingWindow
    {
        readonly Button rehangButton;
        public event Action Rehang;
        public PinnedNoteWindow(StickyNoteCollection n, StickyNote item, int index=0) : base(n,item,true)
        {
            Title="桌面便签 · NoteRope";
            Width=280; Height=250; MinWidth=230; MinHeight=180;
            NoteChrome.Apply(this,true);
            Topmost=true; ShowInTaskbar=false; UseLayoutRounding=true;
            FontFamily=new FontFamily("Microsoft YaHei UI");
            var paperColor=((SolidColorBrush)NotePaper.Background(item.ColorIndex)).Color;
            Background=new LinearGradientBrush(paperColor,Color.FromArgb(255,(byte)(paperColor.R*.65+89),
                (byte)(paperColor.G*.65+89),(byte)(paperColor.B*.65+89)),90);
            SourceInitialized+=delegate {
                var display=WindowsNative.Screens.FirstOrDefault(screen=>screen.DeviceName==notes.Store.State.DisplayDevice) ?? WindowsNative.ScreenAtPointer();
                var area=display.WorkingArea;
                double scale=WindowsNative.MonitorScale(display);
                int width=(int)Math.Round(Width*scale), height=(int)Math.Round(Height*scale);
                int offset=(int)Math.Round((index%6)*32*scale);
                int x=Math.Max(area.Left,area.Right-width-(int)(24*scale)-offset);
                int y=Math.Max(area.Top,Math.Min(area.Bottom-height,area.Top+(int)(110*scale)+offset));
                WindowsNative.SetWindowPos(new System.Windows.Interop.WindowInteropHelper(this).Handle,
                    new IntPtr(-1),x,y,width,height,0x10);
            };
            var root=new DockPanel();
            var bar=new DockPanel { Margin=new Thickness(10,6,8,3), Background=Brushes.Transparent,
                Cursor=Cursors.SizeAll, ToolTip="拖动移动便签，右键查看更多操作" };
            rehangButton=NoteUi.Button("挂回",RequestRehang,"quiet");
            rehangButton.Content=NoteChrome.ReturnLabel();
            rehangButton.ToolTip="挂回便签绳";
            rehangButton.Padding=new Thickness(9,3,9,3);
            rehangButton.Background=NoteUi.Brush("#68FFFFFF");
            System.Windows.Automation.AutomationProperties.SetName(rehangButton,"挂回");
            DockPanel.SetDock(rehangButton,Dock.Right);
            bar.Children.Add(rehangButton);
            bar.Children.Add(NoteChrome.Grip());
            bar.MouseLeftButtonDown+=delegate { if(Mouse.LeftButton==MouseButtonState.Pressed) DragMove(); };
            DockPanel.SetDock(bar,Dock.Top);
            root.Children.Add(bar);
            feedback.Margin=new Thickness(12,2,10,8);
            DockPanel.SetDock(feedback,Dock.Bottom);
            root.Children.Add(feedback);
            text.FontSize=15; text.Padding=new Thickness(9,5,9,8);
            text.Margin=new Thickness(7,0,7,7);
            TextBlock.SetLineHeight(text,24);
            root.Children.Add(text);
            Content=root;
            var context=NoteUi.ContextMenu();
            var returnItem=new MenuItem { Header="挂回绳上" };
            returnItem.Click+=delegate { RequestRehang(); };
            context.Items.Add(returnItem);
            var toBox=new MenuItem { Header="取下到便签盒" };
            toBox.Click+=delegate {
                if (!TrySave()) return;
                try { notes.SetPlacement(note, NotePlacement.Box); Close(); }
                catch(Exception error) { MessageBox.Show(this,"取下失败："+error.Message); }
            };
            context.Items.Add(toBox);
            bar.ContextMenu=context;
        }

        void RequestRehang()
        {
            var handler=Rehang;
            if(TrySave() && handler!=null) handler();
        }
    }
}
