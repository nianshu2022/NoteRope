using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;

namespace ScreenLine
{
    internal static class NoteChrome
    {
        // Keep the native resize frame and caption hit testing without a second title bar.
        internal static void Apply(Window window,bool pinned)
        {
            // Standard window styles let Windows reserve the taskbar when maximizing.
            // WindowChrome takes over the non-client drawing in both cases.
            window.WindowStyle=pinned ? WindowStyle.None : WindowStyle.SingleBorderWindow;
            window.ResizeMode=ResizeMode.CanResize;
            WindowChrome.SetWindowChrome(window,new WindowChrome {
                CaptionHeight=pinned ? 0 : 44, ResizeBorderThickness=new Thickness(6),
                GlassFrameThickness=new Thickness(0), CornerRadius=new CornerRadius(11),
                UseAeroCaptionButtons=false
            });
        }

        internal static void Interactive(UIElement element)
        {
            WindowChrome.SetIsHitTestVisibleInChrome(element,true);
        }

        static Path Stroke(string shape,double width)
        {
            return new Path { Data=Geometry.Parse(shape),Stroke=NotePaper.Ink,StrokeThickness=width,
                StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                Stretch=Stretch.None,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
        }

        static Button Caption(string name,string path,Action action)
        {
            var button=NoteUi.Button(name,action,"quiet");
            var icon=Stroke(path,1.2);
            button.Content=icon;
            button.ToolTip=name;
            button.Width=32; button.Height=30;
            button.Padding=new Thickness(0); button.Margin=new Thickness(1,0,1,0);
            button.Focusable=false;
            ToolTipService.SetInitialShowDelay(button,500);
            AutomationProperties.SetName(button,name);
            Interactive(button);
            return button;
        }

        internal static DockPanel Heading(Window window,string title,Brush paper)
        {
            Apply(window,false);
            var row=new DockPanel { Height=36, Margin=new Thickness(2,0,-5,10), LastChildFill=false };
            var mark=new Canvas { Width=21,Height=22,Margin=new Thickness(0,0,9,0),VerticalAlignment=VerticalAlignment.Center };
            mark.Children.Add(new Path { Data=Geometry.Parse("M4,2 H16 Q19,2 19,5 V14 L13,20 H4 Q1,20 1,17 V5 Q1,2 4,2 Z"),
                Fill=paper, Stroke=NoteUi.Brush("#544F4635"), StrokeThickness=1 });
            mark.Children.Add(new Path { Data=Geometry.Parse("M13,20 V16 Q13,14 15,14 H19 Z"), Fill=NoteUi.Brush("#66564D36") });
            mark.Children.Add(new Path { Data=Geometry.Parse("M5,8 H14 M5,12 H10"),Stroke=NoteUi.Brush("#99554B39"),StrokeThickness=1.4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round });
            row.Children.Add(mark);
            row.Children.Add(new TextBlock { Text=title, FontSize=17, FontWeight=FontWeights.SemiBold,
                Foreground=NotePaper.Ink,VerticalAlignment=VerticalAlignment.Center });
            var close=Caption("关闭","M1,1 L11,11 M1,11 L11,1",window.Close);
            close.Tag="captionClose";
            const string square="M1,1 H11 V11 H1 Z";
            const string restore="M1,4 H9 V12 H1 Z M4,4 V1 H12 V9 H9";
            var maximize=Caption("最大化",square,delegate {
                window.WindowState=window.WindowState==WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            });
            window.StateChanged+=delegate {
                bool full=window.WindowState==WindowState.Maximized;
                ((Path)maximize.Content).Data=Geometry.Parse(full ? restore : square);
                maximize.ToolTip=full ? "还原" : "最大化";
                AutomationProperties.SetName(maximize,(string)maximize.ToolTip);
            };
            var minimize=Caption("最小化","M1,6 H11",delegate { window.WindowState=WindowState.Minimized; });
            foreach (var item in new[]{close,maximize,minimize})
            {
                DockPanel.SetDock(item,Dock.Right);
                row.Children.Add(item);
            }
            return row;
        }

        internal static FrameworkElement Grip()
        {
            var dots=new System.Windows.Controls.Primitives.UniformGrid { Columns=3,Rows=2,Width=18,Height=12,
                HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,0,0) };
            for (int i=0;i<6;i++) dots.Children.Add(new Ellipse { Width=3,Height=3,Fill=NoteUi.Brush("#8A504636") });
            return dots;
        }

        internal static FrameworkElement ReturnLabel()
        {
            var label=new StackPanel { Orientation=Orientation.Horizontal };
            var arrow=Stroke("M5,1 L1,5 L5,9 M1,5 H9 Q14,5 14,9 Q14,13 10,13 H8",1.45);
            arrow.Margin=new Thickness(0,0,6,1);
            label.Children.Add(arrow);
            label.Children.Add(new TextBlock { Text="挂回",VerticalAlignment=VerticalAlignment.Center });
            return label;
        }
    }
}
