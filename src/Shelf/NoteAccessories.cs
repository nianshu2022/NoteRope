using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Markup;

namespace ScreenLine
{
    // The illustrations are drawn in an 80-DIP square. Only the paper moves,
    // so the hook and hit target stay put when the pointer enters or leaves.
    internal sealed class NoteAccessories : Canvas
    {
        internal const double MinWidthForTools=282;
        readonly Button[] tools=new Button[4];
        readonly ClothesClip[] clips=new ClothesClip[4];
        readonly Canvas[] faces=new Canvas[4];
        readonly TranslateTransform[] positions=new TranslateTransform[4];
        readonly EnvelopeIcon envelope=new EnvelopeIcon { Width=80, Height=76, Stretch=Stretch.Fill };
        readonly TextBlock count=new TextBlock { Foreground=Brushes.White, FontWeight=FontWeights.SemiBold, FontSize=12,
            HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center };
        readonly Action wake;
        readonly Button previous,next;
        LineTheme skin;
        bool small;
        static readonly ControlTemplate HitArea=(ControlTemplate)XamlReader.Parse(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>"+
            "<Border Background='#02FFFFFF' CornerRadius='6'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Top'/></Border></ControlTemplate>");

        public NoteAccessories(Action create,Action paste,Action open,Action hide,Action runMotion,Button left,Button right)
        {
            wake=runMotion;
            previous=left; next=right;
            var badge=new Border { Child=count, Background=NoteUi.Brush("#F0374147"), BorderBrush=NoteUi.Brush("#BFFFFFFF"),
                BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(10), MinWidth=22, Height=21, Padding=new Thickness(5,0,5,1) };
            RenderOptions.SetBitmapScalingMode(envelope,BitmapScalingMode.HighQuality);
            var art=new FrameworkElement[]{ Stationery.Pad(), Stationery.Clipboard(), envelope, Stationery.Ribbon() };
            var tips=new[]{"新建便签","粘贴成便签","打开便签盒","收起便签绳"};
            var names=new[]{"＋ 新建","粘贴","便签盒","收起"};
            var actions=new[]{create,paste,open,hide};
            for(int i=0;i<4;i++)
            {
                int index=i;
                var button=tools[i]=MakeButton(names[i],tips[i],actions[i]);
                var host=new Canvas { IsHitTestVisible=false };
                var face=faces[i]=new Canvas { Width=80,Height=80,RenderTransform=positions[i]=new TranslateTransform() };
                var image=art[i];
                image.IsHitTestVisible=false;
                image.Effect=new DropShadowEffect { Color=Color.FromRgb(39,31,20), ShadowDepth=2, BlurRadius=5, Opacity=.28 };
                face.Children.Add(image);
                if (i==2) { face.Children.Add(badge); SetRight(badge,1); SetTop(badge,59); }
                host.Children.Add(face);
                button.Content=host;
                Children.Add(button);
                clips[i]=new ClothesClip();
                Children.Add(clips[i]);
                button.MouseEnter+=delegate { Hover(index,true); };
                button.MouseLeave+=delegate { Hover(index,false); };
            }
            Children.Add(previous); Children.Add(next);
            ArrangeTools(false,MinWidthForTools,false);
        }

        static Button MakeButton(string name,string tip,Action action)
        {
            var button=new Button { Template=HitArea, Cursor=Cursors.Hand, ToolTip=tip, Focusable=false };
            AutomationProperties.SetName(button,name);
            ToolTipService.SetInitialShowDelay(button,350);
            button.Click+=delegate { action(); };
            return button;
        }
        internal static Button Arrow(bool right,Action action)
        {
            string name=right ? "向右滚动" : "向左滚动";
            var button=MakeButton(name,name,action);
            var circle=new Border { Width=28,Height=28,CornerRadius=new CornerRadius(14),
                Background=NoteUi.Brush("#DF323942"),BorderBrush=NoteUi.Brush("#60FFFFFF"),BorderThickness=new Thickness(1),
                Child=new System.Windows.Shapes.Path { Data=Geometry.Parse(right?"M1,1 L6,6 L1,11":"M6,1 L1,6 L6,11"),
                    Stroke=Brushes.White,StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,
                    StrokeEndLineCap=PenLineCap.Round,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center } };
            button.Content=circle;
            button.Width=34; button.Height=32;
            button.IsEnabledChanged+=delegate { circle.Opacity=button.IsEnabled ? 1 : .38; };
            button.MouseEnter+=delegate { circle.Background=NoteUi.Brush("#FF53664D"); };
            button.MouseLeave+=delegate { circle.Background=NoteUi.Brush("#DF323942"); };
            return button;
        }

        public void ArrangeTools(bool compact,double available,bool overflow)
        {
            double width=compact ? (overflow ? 260 : 184) : Math.Max(MinWidthForTools,Math.Min(342,available));
            if (small==compact && Width==width) return;
            small=compact;
            Width=width;
            double spacing=(width-42)/3;
            double inset=(spacing-80)/2;
            Height=small ? 38 : 136;
            for (int i=0;i<4;i++)
            {
                var button=tools[i];
                var host=(Canvas)button.Content;
                host.Width=button.Width=small ? 46 : i==3 ? 42 : 80;
                host.Height=button.Height=small ? 38 : i==3 ? 66 : 98;
                double left=small ? (overflow ? 38 : 0)+i*46 : i*spacing+(i==3 ? 0 : inset);
                SetLeft(button,left);
                clips[i].Visibility=small ? Visibility.Collapsed : Visibility.Visible;
                SetLeft(clips[i],left+button.Width/2-8);
                SetLeft(faces[i],(button.Width-80)/2);
                faces[i].RenderTransformOrigin=new Point(.5,0);
                var group=new TransformGroup();
                double scale=small ? .46 : 1;
                group.Children.Add(new ScaleTransform(scale,scale));
                group.Children.Add(positions[i]);
                faces[i].RenderTransform=group;
                positions[i].Y=small ? 1 : 0;
            }
            SetLeft(previous,small ? 0 : Width/2-35); SetLeft(next,small ? 226 : Width/2+1);
            SetTop(previous,small ? 5 : 102); SetTop(next,small ? 5 : 102);
        }

        public void Update(LineTheme theme,int total)
        {
            if (skin!=theme)
            {
                skin=theme;
                envelope.Apply(theme);
                for (int i=0;i<clips.Length;i++) clips[i].Apply(theme,i);
            }
            count.Text=total>99 ? "99+" : total.ToString();
            AutomationProperties.SetItemStatus(tools[2],total+" 条便签");
            tools[2].ToolTip="打开便签盒 · "+total+" 条";
        }
        public void Align(double width,double depth,double margin)
        {
            if (small || width<=40) return;
            for (int i=0;i<tools.Length;i++)
            {
                double x=(width-margin-Width+GetLeft(tools[i])+tools[i].Width*.5-20)/(width-40);
                double y=21+4*depth*x*(1-x)-40;
                SetTop(clips[i],y-8);
                positions[i].Y=y+15;
            }
        }
        void Hover(int index,bool over)
        {
            if (index==2)
            {
                if (SystemParameters.ClientAreaAnimation) { envelope.Expand(over); wake(); }
                else envelope.Reset();
            }
            var art=(FrameworkElement)faces[index].Children[0];
            var transform=art.RenderTransform as RotateTransform;
            if (transform==null) art.RenderTransform=transform=new RotateTransform(0,40,0);
            double angle=over ? (index%2==0 ? -5 : 5) : 0;
            if (SystemParameters.ClientAreaAnimation)
                transform.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(angle,TimeSpan.FromMilliseconds(220)) {
                    EasingFunction=new CubicEase { EasingMode=EasingMode.EaseOut } });
            else { transform.BeginAnimation(RotateTransform.AngleProperty,null); transform.Angle=angle; }
        }
        public bool Step(double dt)
        {
            if (!envelope.Animating) return false;
            if (SystemParameters.ClientAreaAnimation) envelope.Frame(dt); else envelope.Reset();
            return envelope.Animating;
        }
    }

    internal static class Stationery
    {
        static Brush ColorBrush(string color) { return NoteUi.Brush(color); }
        static Brush Shade(string light,string dark,double angle=90)
        {
            return new LinearGradientBrush(((SolidColorBrush)ColorBrush(light)).Color,((SolidColorBrush)ColorBrush(dark)).Color,angle);
        }
        static void Path(DrawingContext dc,string path,Brush fill)
        {
            dc.DrawGeometry(fill,null,Geometry.Parse(path));
        }
        static void Box(DrawingContext dc,double x,double y,double w,double h,double r,Brush fill)
        {
            dc.DrawRoundedRectangle(fill,null,new Rect(x,y,w,h),r,r);
        }
        static Image Draw(Action<DrawingContext> paint)
        {
            var group=new DrawingGroup();
            using(var dc=group.Open())
            {
                dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,80,80));
                paint(dc);
            }
            group.Freeze();
            return new Image { Width=80,Height=80,Source=new DrawingImage(group),Stretch=Stretch.Fill };
        }
        public static Image Pad()
        {
            return Draw(delegate(DrawingContext dc) {
                dc.PushTransform(new RotateTransform(-4,40,4));
                Box(dc,6,8,58,60,4,Shade("#D29840","#D6AD50"));
                Box(dc,6,6,58,60,4,Shade("#FFE882","#FFECA2"));
                Box(dc,6,5,58,59,4,ColorBrush("#EBC564"));
                Box(dc,6,3,58,59,4,ColorBrush("#FFF2BC"));
                Path(dc,"M6,5 Q6,1 10,1 H60 Q64,1 64,5 V45 Q61,54 46,61 H10 Q6,61 6,57 Z",Shade("#FFF9BE","#FFDD6B",72));
                Box(dc,7,2,56,10,3,Shade("#F9D567","#FFF19F"));
                Path(dc,"M46,61 Q52,55 50,49 Q58,51 64,45 Q60,56 46,61",Shade("#DEA844","#FFFCE1",45));
                Box(dc,19,32,20,4,2,ColorBrush("#A0702C"));
                Box(dc,27,24,4,20,2,ColorBrush("#A0702C"));
                dc.Pop();
                dc.PushTransform(new RotateTransform(34,64,24));
                Box(dc,60,14,12,49,2,ColorBrush("#4097693D"));
                Box(dc,58,10,12,49,2,Shade("#C77A25","#A75819",0));
                Box(dc,58,10,10,49,1,Shade("#FFE392","#E98E2A",0));
                Box(dc,59,13,3,45,1,ColorBrush("#FFE49B"));
                Path(dc,"M58,58 L64,72 L70,58 L66,59 L62,58 Z",Shade("#FBE1AC","#B37E4B",0));
                Path(dc,"M62,67 L64,72 L66,67 Z",ColorBrush("#414549"));
                Box(dc,58,7,12,10,3,Shade("#FFA69B","#D97068",0));
                Box(dc,57.5,14,13,7,1,Shade("#F2F0E7","#797E84",0));
                Box(dc,58,16,12,1,0,ColorBrush("#77929B9B"));
                dc.Pop();
            });
        }
        public static Image Clipboard()
        {
            return Draw(delegate(DrawingContext dc) {
                dc.PushTransform(new RotateTransform(3,40,4));
                Box(dc,12,6,56,65,5,Shade("#486E72","#305258"));
                Box(dc,12,5,56,64,5,Shade("#A4D1CA","#588D8C",56));
                Box(dc,17,13,46,52,2,ColorBrush("#65577573"));
                Box(dc,17,11,46,52,2,Shade("#FFFFFF","#F3EFE1"));
                Box(dc,24,24,30,2,1,ColorBrush("#B6C6C2"));
                Box(dc,24,30,23,2,1,ColorBrush("#B6C6C2"));
                Box(dc,24,36,27,2,1,ColorBrush("#B6C6C2"));
                Box(dc,24,42,14,2,1,ColorBrush("#B6C6C2"));
                Box(dc,25,8,30,9,2,ColorBrush("#695E544B"));
                Box(dc,25,6,30,9,2,Shade("#F1EEE7","#919B9A"));
                Box(dc,33,1,14,10,4,Shade("#F7F6F0","#A3AEAD"));
                Box(dc,37,3,6,4,2,ColorBrush("#647674"));
                Box(dc,26,9,28,2,1,ColorBrush("#F6F6F4"));
                dc.Pop();
                dc.DrawEllipse(Shade("#729EC9","#416B99"),new Pen(ColorBrush("#DFFFFFFF"),1.4),new Point(58,58),14,14);
                Path(dc,"M56,49 H60 V59 L64,55 L67,58 L58,67 L49,58 L52,55 L56,59 Z",Brushes.White);
            });
        }
        public static Image Ribbon()
        {
            return Draw(delegate(DrawingContext dc) {
                Path(dc,"M26,1 H54 V53 L40,45 L26,53 Z",Shade("#98AF95","#4B6A59"));
                Path(dc,"M28,3 H52 V49 L40,42 L28,49 Z",Shade("#91AA90","#587963"));
                Path(dc,"M31,30 L40,21 L49,30 L47,32 L40,25 L33,32 Z",Brushes.White);
            });
        }
    }
}
