using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace ScreenLine
{
    internal sealed class NoteShelfWindow : Window
    {
        const double HiddenY = -226, Spacing = 170;
        readonly StickyNoteCollection notes;
        readonly Action<StickyNote> copy, edit, pin;
        readonly Canvas cards = new Canvas { Height = 202 };
        readonly System.Windows.Shapes.Path rope = new System.Windows.Shapes.Path { Stretch = Stretch.None };
        readonly TranslateTransform slide = new TranslateTransform(0, HiddenY);
        readonly DispatcherTimer pointer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        readonly DispatcherTimer motion = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        readonly SpringMotion sag = new SpringMotion(.55,.66,6);
        readonly PathFigure curve = new PathFigure { StartPoint = new Point(20,21) };
        readonly QuadraticBezierSegment bend = new QuadraticBezierSegment();
        readonly DispatcherTimer breeze = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.6) };
        double windPhase;
        int breezeIndex;
        readonly SpringMotion spring = new SpringMotion(.42, .77, HiddenY);
        readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        readonly ScrollViewer viewport;
        readonly Border toolbar;
        readonly NoteAccessories accessories;
        StickyNote[] hanging = new StickyNote[0];
        int visibleSlots;
        int firstVisible = -1;
        bool compact;

        readonly Button previous, next;
        DateTime edgeSince = DateTime.MaxValue, awaySince = DateTime.MaxValue;
        bool expanded, menuOpen, suppressEdge;
        IntPtr handle;
        Forms.Screen display;
        internal bool ShortcutAvailable { get; private set; }
        internal string ShortcutName
        {
            get
            {
                uint m = notes.Store.State.ToggleModifiers;
                return ((m & 2) != 0 ? "Ctrl+" : "") + ((m & 1) != 0 ? "Alt+" : "") +
                    ((m & 4) != 0 ? "Shift+" : "") + ((m & 8) != 0 ? "Win+" : "") + (Forms.Keys)notes.Store.State.ToggleKey;
            }
        }
        public NoteShelfWindow(StickyNoteCollection collection, Action<string> create, Action paste, Action box,
            Action<StickyNote> copyAction, Action<StickyNote> editAction, Action<StickyNote> pinAction, Action toggle)
        {
            notes = collection; copy = copyAction; edit = editAction; pin = pinAction;
            Title = "NoteRope · 便签绳";
            Width = SystemParameters.WorkArea.Width; Height = 220; WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; ShowActivated = false; Topmost = true; Left = SystemParameters.WorkArea.Left; Top = SystemParameters.WorkArea.Top;
            var root = new Grid { RenderTransform = slide };
            curve.Segments.Add(bend);
            rope.Data = new PathGeometry(new[] { curve });
            root.Children.Add(rope);
            viewport = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = cards, Margin = new Thickness(20,0,20,0) };
            root.Children.Add(viewport);
            previous=NoteAccessories.Arrow(false,delegate { Scroll(-1); });
            next=NoteAccessories.Arrow(true,delegate { Scroll(1); });
            accessories=new NoteAccessories(delegate { create(""); },paste,box,delegate { SetExpanded(false); },RunMotion,previous,next);
            toolbar=new Border { HorizontalAlignment=HorizontalAlignment.Right, VerticalAlignment=VerticalAlignment.Top,
                Margin=new Thickness(0,40,22,0), Child=accessories };
            root.Children.Add(toolbar);
            Content = root;
            toolbar.SizeChanged += delegate { LayoutShelf(); };
            viewport.ScrollChanged += delegate { ShowPage(false); };
            PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e) { Scroll(e.Delta > 0 ? -1 : 1); e.Handled = true; };
            SourceInitialized += delegate {
                var source = (HwndSource)PresentationSource.FromVisual(this);
                handle = source.Handle;
                WindowsNative.PrepareOverlay(handle);
                PositionOnDisplay();
                var state = notes.Store.State;
                if (String.IsNullOrEmpty(StickyNoteStore.TestId))
                    ShortcutAvailable = WindowsNative.RegisterHotKey(handle, 31, state.ToggleModifiers | 0x4000, state.ToggleKey);
                source.AddHook(delegate(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp, ref bool handled) {
                    // Let the underlying title bar receive hits, even through a painted clip.
                    if (msg==0x0084 && display!=null)
                    {
                        var point=WindowsNative.Cursor();
                        if (CaptionCorner(display.WorkingArea,point.X,point.Y,WindowsNative.MonitorScale(display)))
                        {
                            handled=true;
                            return new IntPtr(-1);
                        }
                    }
                    if (msg == 0x0312 && wp.ToInt32() == 31 && ShortcutAvailable) { toggle(); handled = true; }
                    if (msg == 0x02E0 || msg == 0x007E) Dispatcher.BeginInvoke(new Action(PositionOnDisplay));
                    return IntPtr.Zero;
                });
            };
            SizeChanged += delegate { LayoutShelf(); DrawRope(); };
            Loaded += delegate { PositionOnDisplay(); DrawRope(); SetExpanded(true); };
            pointer.Tick += delegate { CheckPointer(); };
            motion.Tick += delegate { Step(clock.Elapsed.TotalSeconds); };
            breeze.Tick += delegate { Blow(); };
            Closed += delegate { pointer.Stop(); motion.Stop(); breeze.Stop(); if (ShortcutAvailable) WindowsNative.UnregisterHotKey(handle, 31); handle = IntPtr.Zero; };
            RefreshNotes();
            pointer.Start();
        }

        Forms.Screen SelectedDisplay()
        {
            return WindowsNative.Screens.FirstOrDefault(s => s.DeviceName == notes.Store.State.DisplayDevice) ?? WindowsNative.ScreenAtPointer();
        }
        internal void PositionOnDisplay()
        {
            if (handle == IntPtr.Zero) return;
            display = SelectedDisplay();
            var area = display.WorkingArea;
            double scale = WindowsNative.MonitorScale(display);
            Width = area.Width / scale;
            WindowsNative.SetWindowPos(handle, new IntPtr(-1), area.Left, area.Top, area.Width, (int)Math.Round(Height * scale), 0x10);
        }
        internal static bool CaptionCorner(System.Drawing.Rectangle area,int x,int y,double scale)
        {
            return area.Contains(x,y) && x>=area.Right-150*scale && y<area.Top+40*scale;
        }
        internal static bool NearEdge(System.Drawing.Rectangle bounds, int x, int y, double scale)
        {
            return x >= bounds.Left && x < bounds.Right - 150 * scale && y >= bounds.Top && y <= bounds.Top + 2 * scale;
        }
        void CheckPointer()
        {
            if (menuOpen || handle == IntPtr.Zero) return;
            if ((WindowsNative.GetAsyncKeyState(1) & 0x8000) != 0)
            {
                edgeSince = DateTime.MaxValue; suppressEdge = true;
                return;
            }
            var cursor = WindowsNative.Cursor();
            var screen = SelectedDisplay();
            bool edge = notes.Store.State.RevealOnTopHover && NearEdge(screen.Bounds, cursor.X, cursor.Y, WindowsNative.MonitorScale(screen));
            var now = DateTime.UtcNow;
            if (edge && !suppressEdge)
            {
                awaySince = DateTime.MaxValue;
                if (edgeSince == DateTime.MaxValue) edgeSince = now;
                if ((now - edgeSince).TotalMilliseconds >= 260 && (!expanded || display.DeviceName != screen.DeviceName) && !WindowsNative.FullScreen(screen, handle))
                {
                    PositionOnDisplay(); SetExpanded(true);
                }
                return;
            }
            if (!edge) suppressEdge = false;
            edgeSince = DateTime.MaxValue;
            var area = display.WorkingArea;
            bool over = area.Contains(cursor.X, cursor.Y) && cursor.Y < area.Top + Height * WindowsNative.MonitorScale(display);
            if (!expanded || over) awaySince = DateTime.MaxValue;
            else if (awaySince == DateTime.MaxValue) awaySince = now.AddMilliseconds(1100);
            else if (now >= awaySince) SetExpanded(false);
        }
        internal void Toggle() { if (!expanded) PositionOnDisplay(); SetExpanded(!expanded); }
        internal void SetExpanded(bool value)
        {
            if (expanded == value) return;
            expanded = value; suppressEdge = !value;
            awaySince = DateTime.MaxValue;
            spring.Target = value ? 0 : HiddenY;
            if (value && SystemParameters.ClientAreaAnimation) { breeze.Start(); Blow(); }
            else { breeze.Stop(); windPhase=0; }
            if (!SystemParameters.ClientAreaAnimation)
            {
                motion.Stop(); clock.Stop(); spring.Snap(spring.Target); slide.Y = spring.Position;
                sag.Snap(sag.Target); DrawRope();
                foreach (Canvas item in cards.Children) ((RotateTransform)item.RenderTransform).Angle=0;
                return;
            }
            RunMotion();
        }
        void RunMotion()
        {
            if (!motion.IsEnabled && handle!=IntPtr.Zero) { clock.Restart(); motion.Start(); }
        }
        void Blow()
        {
            if (!expanded || !SystemParameters.ClientAreaAnimation || cards.Children.Count==0 || menuOpen) return;
            breezeIndex++;
            windPhase=.001;
            RunMotion();
        }
        void Step(double dt)
        {
            clock.Restart();
            spring.Step(dt);
            slide.Y=spring.Position;
            if (!sag.Settled)
            {
                sag.Step(dt);
                ShapeRope();
            }
            bool swaying=false;
            bool unfolding=accessories.Step(dt);
            if (windPhase>0) windPhase+=dt;
            for (int i=0; i<cards.Children.Count; i++)
            {
                var hanger=(NoteHanger)cards.Children[i];
                double phase=windPhase-.07*i;
                if (windPhase>0 && phase<1.8) swaying=true;
                // Each gust travels along the rope. Keep the paper still under the pointer.
                double wind=phase<=0 || phase>=1.8 ? 0 :
                    Math.Sin(phase*5.2)*Math.Sin(Math.PI*phase/1.8)*(breezeIndex%2==0 ? -1 : 1)*(1.2+.22*(i%3));
                hanger.Swing.Target=hanger.IsMouseOver || menuOpen || !expanded ? 0 : wind;
                hanger.Swing.Step(dt);
                hanger.Tilt.Angle=hanger.Swing.Position;
                swaying |= !hanger.Swing.Settled;
            }
            if (!swaying) windPhase=0;
            if (spring.Settled && sag.Settled && !swaying && !unfolding) { motion.Stop(); clock.Stop(); }
        }
        internal void Land(StickyNote note)
        {
            if (!expanded || !SystemParameters.ClientAreaAnimation) return;
            var item=cards.Children.Cast<NoteHanger>().FirstOrDefault(x=>x.Tag==note);
            if (item==null) return;
            item.Swing.Velocity=note.ColorIndex%2==0 ? -27 : 27;
            sag.Velocity=Math.Min(32,sag.Velocity+20);
            RunMotion();
        }
        sealed class NoteHanger : Canvas
        {
            public readonly SpringMotion Swing=new SpringMotion(.78,.34,0);
            public readonly RotateTransform Tilt=new RotateTransform(0,82,20);
            public NoteHanger() { RenderTransform=Tilt; }
        }
        void LayoutShelf()
        {
            if (ActualWidth < 200 || toolbar.ActualWidth < 1) return;
            compact = ActualWidth < 530;
            // Give the hanging tools more space without displacing a visible card.
            double room=ActualWidth-54-12;
            visibleSlots=Math.Max(1,(int)((compact ? ActualWidth-24 : room-NoteAccessories.MinWidthForTools)/Spacing));
            accessories.ArrangeTools(compact,room-visibleSlots*Spacing,hanging.Length>visibleSlots);
            toolbar.Margin=compact ? new Thickness(0,180,0,0) : new Thickness(0,40,22,0);
            toolbar.HorizontalAlignment=compact ? HorizontalAlignment.Center : HorizontalAlignment.Right;
            int start = Math.Max(0, firstVisible);
            double right = compact ? 6 : accessories.Width + 34;
            double left = compact ? 6 : 20;
            previous.Visibility=next.Visibility=hanging.Length>visibleSlots ? Visibility.Visible : Visibility.Collapsed;
            viewport.Width = visibleSlots * Spacing + 12;
            viewport.Margin = new Thickness(left,0,right,0);
            cards.Width = Math.Max(1,hanging.Length * Spacing + 12);
            if (start + visibleSlots > hanging.Length) viewport.ScrollToHorizontalOffset(Math.Max(0,hanging.Length-visibleSlots)*Spacing);
            ShowPage(true);
        }

        void Scroll(int direction)
        {
            int start = Math.Max(0, Math.Min(hanging.Length - visibleSlots, firstVisible + direction));
            viewport.ScrollToHorizontalOffset(start * Spacing);
        }
        internal void RevealNote(StickyNote note)
        {
            int index = Array.IndexOf(hanging,note);
            if (index < 0) return;
            if (index < firstVisible || index >= firstVisible + visibleSlots)
                viewport.ScrollToHorizontalOffset(Math.Min(index, Math.Max(0,hanging.Length-visibleSlots))*Spacing);
            SetExpanded(true);
        }
        void DrawRope()
        {
            if (ActualWidth < 60) return;
            RopeLine.Apply(rope, LineTheme.FromId(notes.Store.State.Theme));
            ShapeRope();
        }
        void ShapeRope()
        {
            double depth=compact ? Math.Min(9,sag.Position) : sag.Position;
            accessories.Align(ActualWidth,depth,toolbar.Margin.Right);
            bend.Point1=new Point(ActualWidth/2,21+2*depth);
            bend.Point2=new Point(ActualWidth-20,21);
            AlignClips();
        }
        void AlignClips()
        {
            if (ActualWidth <= 40) return;
            var origin = viewport.TranslatePoint(new Point(0,0), (UIElement)Content);
            foreach (Canvas item in cards.Children)
            {
                double offset = Math.Max(0, (viewport.ViewportWidth - cards.Width) / 2);
                double x = Math.Max(0, Math.Min(1, (origin.X - 20 + offset + Canvas.GetLeft(item) + 82 - viewport.HorizontalOffset) / (ActualWidth - 40)));
                double depth=compact ? Math.Min(9,sag.Position) : sag.Position;
                Canvas.SetTop(item,(compact ? -3 : 1)+4*depth*x*(1-x));
            }
        }
        public void RefreshNotes()
        {
            accessories.Update(LineTheme.FromId(notes.Store.State.Theme),notes.Items.Count);
            var previousFirst = hanging.FirstOrDefault();
            int before=hanging.Length;
            hanging = notes.Items.Where(x=>x.Placement==NotePlacement.Rope).ToArray();
            sag.Target=6+Math.Min(8,hanging.Length)*1.9;
            if (!expanded || !SystemParameters.ClientAreaAnimation) sag.Snap(sag.Target);
            else if (before!=hanging.Length)
            {
                sag.Velocity=hanging.Length<before ? -29 : 24;
                RunMotion();
            }
            if (hanging.Length > 0 && previousFirst != hanging[0]) viewport.ScrollToLeftEnd();
            var animateShift=expanded && SystemParameters.ClientAreaAnimation && before!=hanging.Length;
            var positions=animateShift ? cards.Children.Cast<Canvas>().ToDictionary(h=>h.Tag,h=>h.TranslatePoint(new Point(),(UIElement)Content).X) : null;
            LayoutShelf();
            DrawRope();
            if (animateShift)
            {
                UpdateLayout();
                foreach (Canvas item in cards.Children)
                {
                    double from;
                    if (!positions.TryGetValue(item.Tag,out from))
                    {
                        // Let adjacent cards make room before revealing a new one.
                        if (positions.Count>0 && hanging.Length>before)
                        {
                            var fade=new System.Windows.Media.Animation.DoubleAnimation(0,1,TimeSpan.FromMilliseconds(170)) {
                                FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop
                            };
                            item.BeginAnimation(OpacityProperty,fade);
                        }
                        continue;
                    }
                    double to=item.TranslatePoint(new Point(),(UIElement)Content).X;
                    if (Math.Abs(from-to)<1 || Math.Abs(from-to)>Spacing*2) continue;
                    var left=Canvas.GetLeft(item);
                    var movement=new System.Windows.Media.Animation.DoubleAnimation(left+from-to,left,TimeSpan.FromMilliseconds(300)) {
                        EasingFunction=new System.Windows.Media.Animation.CubicEase { EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut },
                        FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop
                    };
                    item.BeginAnimation(Canvas.LeftProperty,movement);
                }
            }
        }

        void ShowPage(bool force)
        {
            if (visibleSlots == 0) return;
            int start = Math.Max(0, Math.Min(hanging.Length - visibleSlots, (int)Math.Round(viewport.HorizontalOffset / Spacing)));
            previous.IsEnabled = start > 0;
            next.IsEnabled = start + visibleSlots < hanging.Length;
            if (!force && start == firstVisible) { AlignClips(); return; }
            firstVisible = start;
            var theme = LineTheme.FromId(notes.Store.State.Theme);
            var visible = hanging.Skip(start).Take(visibleSlots).ToArray();
            var old = cards.Children.Cast<Canvas>().ToDictionary(item => ((StickyNote)item.Tag).Id);
            foreach (var item in old.Values)
                if (!visible.Contains((StickyNote)item.Tag) || ((ClothesClip)item.Children[1]).Appearance != theme) cards.Children.Remove(item);
            for (int i=0; i<visible.Length; i++)
            {
                var note = visible[i];
                Canvas hanger;
                if (!old.TryGetValue(note.Id,out hanger) || hanger.Parent == null)
                {
                    hanger = CreateCard(note,theme);
                    cards.Children.Insert(i,hanger);
                }
                else
                {
                    if (cards.Children.IndexOf(hanger) != i)
                    {
                        cards.Children.Remove(hanger); cards.Children.Insert(i,hanger);
                    }
                    ((TextBlock)((DockPanel)((Border)hanger.Children[0]).Child).Children[1]).Text = note.Preview;
                }
                double x=6+(start+i)*Spacing;
                if (!Object.Equals(hanger.GetAnimationBaseValue(Canvas.LeftProperty),x))
                {
                    hanger.BeginAnimation(Canvas.LeftProperty,null);
                    Canvas.SetLeft(hanger,x);
                }
            }
            AlignClips();
        }
        internal StickyNote[] RemovedCards(System.Collections.Generic.HashSet<string> remaining)
        {
            if (!expanded || cards.Children.Count==0) return new StickyNote[0];
            return cards.Children.Cast<Canvas>().Select(x=>(StickyNote)x.Tag).Where(n=>!remaining.Contains(n.Id)).ToArray();
        }
        internal Border Paper(StickyNote n, bool requireVisible)
        {
            if (requireVisible && (!expanded || slide.Y < -10)) return null;
            var item=cards.Children.Cast<Canvas>().FirstOrDefault(x=>x.Tag==n);
            return item==null ? null : (Border)item.Children[0];
        }
        internal void PrepareLanding(StickyNote note)
        {
            RevealNote(note);
            UpdateLayout();
            ShowPage(true);
            UpdateLayout();
        }
        Canvas CreateCard(StickyNote n, LineTheme theme)
        {
            var hanger = new NoteHanger { Width = 164, Height = 184, Tag = n };
            if (expanded && SystemParameters.ClientAreaAnimation)
            {
                hanger.Swing.Velocity = n.ColorIndex%2==0 ? 16 : -16;
                RunMotion();
            }
            var card = new Border { Width = 148, Height = 132, Padding = new Thickness(12,18,12,8),
                Background = NotePaper.Background(n.ColorIndex), CornerRadius = new CornerRadius(10),
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 12, ShadowDepth = 3, Opacity = .17 }, Cursor = Cursors.Hand };
            Canvas.SetLeft(card, 8); Canvas.SetTop(card, 26);
            var panel = new DockPanel();
            var tools = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            card.ToolTip = "单击复制全文，双击编辑";
            ToolTipService.SetInitialShowDelay(card, 900);
            tools.Children.Add(NoteUi.Button("置顶", delegate { pin(n); }, "quiet"));
            tools.Children.Add(NoteUi.Button("编辑", delegate { edit(n); }, "quiet"));
            DockPanel.SetDock(tools, Dock.Bottom); panel.Children.Add(tools);
            panel.Children.Add(new TextBlock { Text = n.Preview, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis,
                MaxHeight = 66, LineHeight=20, LineStackingStrategy=LineStackingStrategy.BlockLineHeight, VerticalAlignment=VerticalAlignment.Top, FontSize = 14, Foreground = NotePaper.Ink });
            card.Child = panel;
            var click = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Forms.SystemInformation.DoubleClickTime) };
            click.Tick += delegate { click.Stop(); if (IsLoaded && notes.Items.Contains(n)) copy(n); };
            card.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e) {
                e.Handled = true;
                if (e.ClickCount == 2 && click.IsEnabled) { click.Stop(); edit(n); }
                else { click.Stop(); click.Start(); }
            };
            var clip = new ClothesClip(theme, n.ColorIndex) { IsHitTestVisible = true, Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = "置于桌面" };
            clip.MouseEnter += delegate { clip.Open(); }; clip.MouseLeave += delegate { clip.Reset(); };
            clip.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e) { e.Handled = true; pin(n); };
            Canvas.SetLeft(clip, 74); Canvas.SetTop(clip, 7); hanger.Children.Add(card); hanger.Children.Add(clip);
            var menu = NoteUi.ContextMenu();
            menu.Opened += delegate { menuOpen = true; click.Stop(); };
            menu.Closed += delegate { menuOpen = false; awaySince = DateTime.MaxValue; };
            Add(menu, "编辑", delegate { edit(n); });
            Add(menu, "复制", delegate { copy(n); });
            Add(menu, "置于桌面", delegate { pin(n); });
            Add(menu, "取下到便签盒", delegate {
                try { notes.SetPlacement(n, NotePlacement.Box); }
                catch (Exception e) { MessageBox.Show("取下失败：" + e.Message); }
            });
            NoteUi.Danger(Add(menu, "删除", delegate { NoteUi.Delete(this, notes, new[] { n }); }));
            card.ContextMenu = menu;
            return hanger;
        }
        static MenuItem Add(ContextMenu menu, string label, Action action)
        {
            var item = new MenuItem { Header = label };
            item.Click += delegate { action(); }; menu.Items.Add(item); return item;
        }
    }
}
