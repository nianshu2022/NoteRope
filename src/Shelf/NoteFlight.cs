using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ScreenLine
{
    // Capture only the note control. Screen positions are in physical pixels until
    // they are converted to local coordinates by the temporary overlay.
    internal sealed class NoteFrame
    {
        public Rect Bounds;
        public BitmapSource Pixels;

        public static Rect ScreenRect(FrameworkElement element)
        {
            if (element==null || !element.IsVisible || PresentationSource.FromVisual(element)==null ||
                element.ActualWidth<1 || element.ActualHeight<1) return Rect.Empty;
            // Resizable borderless windows include an invisible sizing frame.
            if (element is Window) element=(FrameworkElement)VisualTreeHelper.GetChild(element,0);
            return new Rect(element.PointToScreen(new Point()),element.PointToScreen(new Point(element.ActualWidth,element.ActualHeight)));
        }

        public static NoteFrame Take(FrameworkElement element)
        {
            if (!SystemParameters.ClientAreaAnimation) return null;
            var bounds=ScreenRect(element);
            if (bounds.IsEmpty || bounds.Width<1 || bounds.Height<1) return null;
            double scale=Math.Min(1,1024/Math.Max(bounds.Width,bounds.Height));
            int w=(int)Math.Ceiling(bounds.Width*scale), h=(int)Math.Ceiling(bounds.Height*scale);
            var picture=new DrawingVisual();
            var window=element as Window;
            var source=window==null ? element : (FrameworkElement)VisualTreeHelper.GetChild(window,0);
            // A VisualBrush includes the layout offset of its root visual.
            // Start at that offset so the bottom buttons and rounded corners survive.
            using (var dc=picture.RenderOpen())
                dc.DrawRectangle(new VisualBrush(source) { Stretch=Stretch.Fill, ViewboxUnits=BrushMappingMode.Absolute,
                    Viewbox=new Rect((Point)VisualTreeHelper.GetOffset(source),source.RenderSize) },null,new Rect(0,0,w,h));
            var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            bitmap.Render(picture);
            bitmap.Freeze();
            return new NoteFrame { Bounds=bounds, Pixels=bitmap };
        }
    }

    internal sealed class NoteFlight : Window
    {
        readonly FrameworkElement target;
        readonly Stopwatch clock=new Stopwatch();
        readonly DispatcherTimer timeout=new DispatcherTimer { Interval=TimeSpan.FromSeconds(1) };
        readonly Grid paper=new Grid { RenderTransformOrigin=new Point(.5,.5) };
        readonly RotateTransform turn=new RotateTransform();
        readonly Image face=new Image { Stretch=Stretch.Fill };
        readonly BitmapSource front,back;
        readonly ScaleTransform fold=new ScaleTransform(1,1);
        readonly Rect startPixels;
        readonly bool falling, skipOverlay;
        Rect start;
        bool finished;
        public event Action Arrived;

        public NoteFlight(NoteFrame source, FrameworkElement destination)
        {
            startPixels=source.Bounds;
            target=destination;
            falling=target==null;
            WindowStyle=WindowStyle.None;
            ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true;
            Background=Brushes.Transparent;
            ShowInTaskbar=false;
            ShowActivated=false;
            Topmost=true;
            IsHitTestVisible=false;
            var area=startPixels;
            if (falling) area.Height+=310;
            else
            {
                var end=NoteFrame.Take(target);
                if (end==null) throw new InvalidOperationException("动画目标尚未完成布局");
                area.Union(end.Bounds);
                area.Height+=260; // The shelf can be sliding into view.
                back=end.Pixels;
            }
            area.Inflate(72,84);
            // Avoid allocating a desktop-sized surface across distant monitors.
            skipOverlay=area.Width*area.Height>8500000 || area.Width>8192 || area.Height>8192;
            var stage=new Canvas { IsHitTestVisible=false };
            Content=stage;
            var transform=new TransformGroup();
            transform.Children.Add(fold);
            transform.Children.Add(turn);
            paper.RenderTransform=transform;
            face.Source=front=source.Pixels;
            paper.Children.Add(face);
            stage.Children.Add(paper);
            SourceInitialized+=delegate {
                var hwnd=new WindowInteropHelper(this).Handle;
                WindowsNative.PrepareOverlay(hwnd);
                WindowsNative.PassMouse(hwnd,true);
                WindowsNative.SetWindowPos(hwnd,new IntPtr(-1),(int)Math.Floor(area.X),(int)Math.Floor(area.Y),
                    (int)Math.Ceiling(area.Width),(int)Math.Ceiling(area.Height),0x10);
            };
            timeout.Tick+=delegate { Finish(false); };
            Closed+=delegate { Cleanup(); };
        }

        public void Play()
        {
            if (skipOverlay) { Finish(false); return; }
            Show();
            start=Local(startPixels);
            Paint(0);
            if (finished) return;
            if (target!=null) target.Opacity=0;
            clock.Start();
            CompositionTarget.Rendering+=Render;
            timeout.Start();
        }

        Rect Local(Rect physical) { return new Rect(PointFromScreen(physical.TopLeft),PointFromScreen(physical.BottomRight)); }

        void Render(object sender, EventArgs args)
        {
            if (finished) return;
            double t=clock.Elapsed.TotalSeconds/(falling ? .38 : .46);
            if (t>=1 || !SystemParameters.ClientAreaAnimation) { Finish(true); return; }
            Paint(t);
        }

        void Paint(double t)
        {
            double ease=t*t*t*(10+t*(-15+6*t));
            var end=start;
            if (!falling)
            {
                var pixels=NoteFrame.ScreenRect(target);
                if (pixels.IsEmpty) { Finish(false); return; }
                end=Local(pixels);
            }
            double lift=Math.Sin(Math.PI*ease);
            double w=start.Width+(end.Width-start.Width)*ease;
            double h=start.Height+(end.Height-start.Height)*ease;
            double x=start.Left+(end.Left-start.Left)*ease;
            double y=start.Top+(end.Top-start.Top)*ease-30*lift;
            if (falling)
            {
                y=start.Top+100*t+145*t*t;
                x+=22*t*t;
                turn.Angle=23*t*t;
                // Keep the paper opaque while it crosses the neighboring text.
                double fade=Math.Max(0,(t-.66)/.34);
                paper.Opacity=1-fade*fade*(3-2*fade);
            }
            else
            {
                turn.Angle=(end.X<start.X ? -6 : 6)*lift;
                // Turn over at the edge. Never superimpose two layouts of the text.
                double edge=Math.Cos(Math.PI*ease);
                fold.ScaleX=Math.Max(.055,Math.Abs(edge));
                face.Source=edge>=0 ? front : back;
            }
            paper.Width=w; paper.Height=h;
            Canvas.SetLeft(paper,x); Canvas.SetTop(paper,y);
        }

        public void Finish(bool landed)
        {
            if (finished) return;
            Cleanup();
            Close();
            if (landed && Arrived!=null) Arrived();
        }

        void Cleanup()
        {
            if (finished) return;
            finished=true;
            CompositionTarget.Rendering-=Render;
            timeout.Stop(); clock.Stop();
            if (target!=null) target.Opacity=1;
        }
    }
}
