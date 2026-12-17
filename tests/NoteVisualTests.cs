using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ScreenLine.Tests
{
    internal static partial class StickyNoteWindowTests
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr wParam,IntPtr lParam);
        static int HitRegion(Window w,FrameworkElement item,double x,double y)
        {
            Point p=item.PointToScreen(new Point(x,y));
            var packed=new IntPtr((((int)p.Y & 65535)<<16) | ((int)p.X & 65535));
            return SendMessage(new System.Windows.Interop.WindowInteropHelper(w).Handle,0x84,IntPtr.Zero,packed).ToInt32();
        }
        static void CheckChrome(Window w,bool pinned)
        {
            var handle=new System.Windows.Interop.WindowInteropHelper(w).Handle;
            WindowsNative.Rectangle outer;
            WindowsNative.GetWindowRect(handle,out outer);
            var root=(FrameworkElement)VisualTreeHelper.GetChild(w,0);
            var start=root.PointToScreen(new Point());
            var end=root.PointToScreen(new Point(root.ActualWidth,root.ActualHeight));
            Console.WriteLine("{0} 外框 {1},{2}-{3},{4} 客户区 {5}-{6}",w.Title,outer.Left,outer.Top,outer.Right,outer.Bottom,start,end);
            Check(Math.Abs(start.Y-outer.Top)<1.1 && Math.Abs(start.X-outer.Left)<1.1 &&
                Math.Abs(end.Y-outer.Bottom)<1.1 && Math.Abs(end.X-outer.Right)<1.1,w.Title+" 客户区铺满实际窗口，无额外系统边条");
            int edge=HitRegion(w,root,2,80);
            int[] corners={HitRegion(w,root,4,4),HitRegion(w,root,root.ActualWidth-4,4),
                HitRegion(w,root,4,root.ActualHeight-4),HitRegion(w,root,root.ActualWidth-4,root.ActualHeight-4)};
            Check(edge==10 && corners.SequenceEqual(new[]{13,14,16,17}) && w.ResizeMode==ResizeMode.CanResize,w.Title+" 左边缘和四角可拖动缩放");
            if (pinned)
            {
                var back=Field<Button>(w,"rehangButton");
                Check(HitRegion(w,back,20,12)==1 && HitRegion(w,root,50,20)==1,"桌面便签拖动区、挂回按钮接收鼠标操作");
                return;
            }
            var panel=(DockPanel)w.Content;
            var header=(panel.Children[0] as DockPanel) ?? (DockPanel)((StackPanel)panel.Children[0]).Children[0];
            var buttons=header.Children.OfType<Button>().ToArray();
            var caption=buttons.Take(3).ToArray();
            Check(HitRegion(w,header,40,16)==2 && buttons.All(b=>HitRegion(w,b,12,14)==1),w.Title+" 标题可拖动且右侧按钮可点击");
            Check(caption.Length==3 && caption.All(b=>b.ActualWidth>=30 && b.ToolTip!=null),w.Title+" 三个窗口操作有提示和独立点击区");
            ClickButton(caption[1]); Pump(160);
            Check(w.WindowState==WindowState.Maximized && (string)caption[1].ToolTip=="还原",w.Title+" 最大化并显示还原");
            var area=System.Windows.Forms.Screen.FromHandle(handle).WorkingArea;
            var closeEdge=caption[0].PointToScreen(new Point(caption[0].ActualWidth,0));
            var contentEnd=panel.PointToScreen(new Point(0,panel.ActualHeight));
            Console.WriteLine("最大化工作区 {0} 关闭按钮 {1} 内容下沿 {2}",area,closeEdge,contentEnd.Y);
            Check(closeEdge.X<=area.Right && closeEdge.Y>=area.Top && contentEnd.Y<=area.Bottom,w.Title+" 最大化后操作区完整可见");
            ClickButton(caption[1]); Pump(150);
            Check(w.WindowState==WindowState.Normal && (string)caption[1].ToolTip=="最大化",w.Title+" 正常还原");
            ClickButton(caption[2]); Pump(100);
            Check(w.WindowState==WindowState.Minimized,w.Title+" 最小化");
            w.WindowState=WindowState.Normal; w.Activate(); Pump(150);
        }

        static void ReviewMotion(string root)
        {
            using(var controller=new NoteRopeController(new StickyNoteStore(root)))
            {
                var shelf=Field<NoteShelfWindow>(controller,"shelf");
                var notes=Field<StickyNoteCollection>(controller,"notes");
                var flights=Field<System.Collections.Generic.Dictionary<string,NoteFlight>>(controller,"flights");
                var pins=Field<System.Collections.Generic.Dictionary<string,PinnedNoteWindow>>(controller,"pins");
                var sag=Field<SpringMotion>(shelf,"sag");
                var pointer=Field<System.Windows.Threading.DispatcherTimer>(shelf,"pointer");
                pointer.Stop();
                var light=sag.Position;
                notes.Create("会议纪要");
                notes.Create("周末散步");
                var note=notes.Create("便签绳 · 动效测试\n下午三点出发");
                Pump(750);
                Check(sag.Position>light+4 && Math.Abs(sag.Position-sag.Target)<.1,"增加便签后绳子下垂并稳定");
                if (!SystemParameters.ClientAreaAnimation)
                {
                    Call(controller,"Pin",note); Call(controller,"Rehang",note); Pump(80);
                    Check(flights.Count==0 && shelf.Paper(note,true).Opacity==1,"系统禁用动画时直接完成切换");
                    return;
                }
                Call(shelf,"Blow"); Pump(300);
                var cards=Field<Canvas>(shelf,"cards");
                Check(cards.Children.Cast<Canvas>().Any(c=>Math.Abs(((RotateTransform)c.RenderTransform).Angle)>.05),"微风按顺序带动便签摆动");
                var neighbor=(Canvas)cards.Children[1];
                double loaded=sag.Position;
                Call(controller,"Pin",note);
                Check(flights.ContainsKey(note.Id) && pins[note.Id].Opacity==0,"取下时只显示飞行纸张");
                var flight=flights[note.Id];
                var surface=Field<Grid>(flight,"paper");
                double from=Canvas.GetLeft(surface);
                Pump(85);
                double shift=Canvas.GetLeft(neighbor)-(double)neighbor.GetAnimationBaseValue(Canvas.LeftProperty);
                Check(shift>0 && shift<170,"取下便签时相邻卡片平滑补位");
                Pump(60);
                Check(sag.Position<loaded && Math.Abs(from-Canvas.GetLeft(surface))>5 && surface.Width>148,"取下时绳子回弹，纸张移动并放大");
                SavePreview(flight,"ReviewTakeOff");
                var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
                png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(Field<System.Windows.Media.Imaging.BitmapSource>(flight,"front")));
                using (var output=System.IO.File.Create(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ReviewFront.png"))) png.Save(output);
                Pump(400);
                Check(Canvas.GetLeft(neighbor)==(double)neighbor.GetAnimationBaseValue(Canvas.LeftProperty),"补位结束后卡片停在目标位置");
                Check(flights.Count==0 && pins[note.Id].Opacity==1 && pins[note.Id].IsVisible,"取下落地后桌面窗口恢复并清理动画");
                shelf.SetExpanded(false); Pump(550);
                Call(controller,"Rehang",note); Pump(160);
                Check(flights.ContainsKey(note.Id) && shelf.Paper(note,false).Opacity==0,"收起时挂回自动展开并向绳上飞行");
                SavePreview(flights[note.Id],"ReviewReturn");
                Pump(500);
                Check(shelf.Paper(note,true).Opacity==1 && flights.Count==0 && pins.Count==0,"挂回落地后恢复纸张且无重复窗口");
                Call(controller,"Pin",note); Pump(55); Call(controller,"Rehang",note); Pump(55); Call(controller,"Pin",note);
                Pump(590);
                Check(flights.Count==0 && pins.Count==1 && pins[note.Id].Opacity==1 && note.Placement==NotePlacement.Desktop,"快速反向切换只留下一个可见桌面便签");
                Call(controller,"Rehang",note); Pump(90); notes.Delete(note);
                Check(flights.Count==1 && new StickyNoteStore(root).State.Notes.All(n=>n.Id!=note.Id),"飞行中删除先持久化再播放掉落");
                var fall=flights[note.Id];
                var fallingPaper=Field<Grid>(fall,"paper");
                double top=Canvas.GetTop(fallingPaper);
                Pump(150);
                Check(Canvas.GetTop(fallingPaper)>top+10 && fallingPaper.Opacity==1,"删除便签经过相邻文字时纸张保持不透明");
                Pump(150);
                Check(Field<RotateTransform>(fall,"turn").Angle>5 && fallingPaper.Opacity<.95,"移出后旋转并淡出");
                SavePreview(fall,"ReviewFall");
                Pump(370);
                Check(flights.Count==0 && shelf.Paper(note,false)==null,"掉落完成不残留动画或便签");
                var last=notes.Items[0];
                Call(controller,"Pin",last); Pump(70); notes.Delete(last); Pump(90);
                Check(flights.ContainsKey(last.Id) && pins.Count==0,"删除置顶便签也显示掉落");
                Pump(430);
                var pending=notes.Create("待挂便签");
                var another=notes.Create("便签盒多选");
                var batch=new[]{another,pending};
                notes.SetPlacements(batch,NotePlacement.Box);
                controller.ShowBox(); Pump(180);
                var box=Field<NoteBoxWindow>(controller,"box");
                ClickButton(Field<Button>(box,"waiting")); Pump(80);
                Call(controller,"RehangMany",(object)batch);
                Check(flights.Count==2 && batch.All(n=>shelf.Paper(n,false).Opacity==0),"两张待挂便签从便签盒同时飞向绳子");
                Pump(590);
                Check(flights.Count==0 && batch.All(n=>shelf.Paper(n,true).Opacity==1),"批量挂回后每张便签恢复可见");
                notes.SetPlacements(batch,NotePlacement.Box); Pump(100);
                notes.DeleteMany(batch);
                Check(flights.Count==2 && batch.All(n=>flights.ContainsKey(n.Id)),"便签盒删除待挂便签也播放掉落");
                Pump(480);
                Check(flights.Count==0 && Field<ListBox>(box,"list").Items.Count==0,"待挂列表删除后没有残影");
                Check(!System.IO.File.Exists(System.IO.Path.Combine(root,"error.log")),"动效运行期间没有未处理异常");
                Call(controller,"Pin",notes.Items[0]);
            }
            Pump(80);
            Check(!Application.Current.Windows.Cast<Window>().Any(w=>w is NoteFlight),"退出时释放所有飞行窗");
        }

        static void ReviewViews(string root)
        {
            var store=new StickyNoteStore(root);
            var notes=new StickyNoteCollection(store);
            var first=notes.Create("周五 14:30  产品评审\n带上新配色样稿和上周的反馈。");
            var next=notes.Create("买菜清单\n牛奶、蘑菇、燕麦、咖啡豆");
            var third=notes.Create("出发前记得关窗");
            notes.SetPlacement(next,NotePlacement.Box);
            notes.SetPlacement(third,NotePlacement.Desktop);
            var longNote=notes.Create("项目交付说明 · "+new string('长',220)+"\r\n第二段");
            var editor=new StickyNoteWindow(notes,longNote);
            editor.Width=editor.MinWidth; editor.Height=editor.MinHeight; editor.Show(); Pump(100);
            SavePreview(editor,"ReviewEditor");
            CheckChrome(editor,false);
            var draft=Field<TextBox>(editor,"text");
            Check(draft.VerticalOffset==0 && draft.CaretIndex==0,"长文首次打开从开头显示");
            using (var locked=new System.IO.FileStream(System.IO.Path.Combine(root,"notes.json"),System.IO.FileMode.Open,System.IO.FileAccess.Read,System.IO.FileShare.Read))
            {
                draft.Text="勿丢失：中文草稿";
                var title=(DockPanel)((DockPanel)editor.Content).Children[0];
                ClickButton(title.Children.OfType<Button>().First()); Pump(100);
                Check(editor.IsVisible && draft.Text=="勿丢失：中文草稿","点击标题栏关闭时保存失败仍保留草稿");
                var retry=Field<Button>(editor,"retry");
                SavePreview(editor,"ReviewRetry");
                Check(retry.IsVisible && retry.ActualWidth>36 && draft.IsVisible,"最小编辑窗可见保存失败提示和重试按钮");
            }
            ClickButton(Field<Button>(editor,"retry")); Pump(50);
            Check(!Field<Button>(editor,"retry").IsVisible && new StickyNoteStore(root).State.Notes.First().Content==draft.Text,"点击重试写入磁盘并收起提示");
            draft.Text="项目交付说明 · "+new string('长',220);
            ClickButton(((DockPanel)((DockPanel)editor.Content).Children[0]).Children.OfType<Button>().First());
            Check(!editor.IsVisible && longNote.Content==draft.Text,"标题栏关闭前保存编辑内容");
            var pin=new PinnedNoteWindow(notes,third);
            pin.Width=pin.MinWidth; pin.Height=pin.MinHeight; pin.Show(); Pump(100);
            SavePreview(pin,"ReviewPin");
            CheckChrome(pin,true);
            using (var locked=new System.IO.FileStream(System.IO.Path.Combine(root,"notes.json"),System.IO.FileMode.Open,System.IO.FileAccess.Read,System.IO.FileShare.Read))
            {
                Field<TextBox>(pin,"text").Text="出发前记得关窗、断电";
                ClickButton(Field<Button>(pin,"rehangButton")); Pump(50);
                SavePreview(pin,"ReviewPinRetry");
                Check(pin.IsVisible && Field<Button>(pin,"retry").IsVisible,"置顶便签挂回失败保留窗口和重试入口");
            }
            ClickButton(Field<Button>(pin,"retry"));
            Check(new StickyNoteStore(root).State.Notes.Single(x=>x.Id==third.Id).Content=="出发前记得关窗、断电","置顶便签重试成功");
            pin.Close();
            StickyNote editing=null;
            var box=new NoteBoxWindow(notes,delegate {},delegate {},n=>editing=n,delegate {},delegate {},delegate {});
            box.Show(); Pump(100);
            var list=Field<ListBox>(box,"list");
            var search=Field<TextBox>(box,"search");
            list.SelectedItem=first; Pump(60);
            SavePreview(box,"ReviewBox");
            box.Width=box.MinWidth; box.Height=box.MinHeight; list.SelectAll(); Pump(100);
            SavePreview(box,"ReviewCompact");
            CheckChrome(box,false);
            search.Text="找不到的文字"; Pump(60);
            SavePreview(box,"ReviewEmpty");
            Check(Field<TextBlock>(box,"empty").IsVisible && !Field<Button>(box,"deleteButton").IsEnabled,"搜索无结果时禁用删除");
            ClickButton(Field<Button>(box,"clearSearch")); Pump(50);
            Check(search.Text=="" && search.IsKeyboardFocused && list.Items.Count==4,"清空筛选恢复列表和搜索焦点");
            search.Text="产品评审"; Pump(60);
            Check(!box.HandleKey(Key.Delete,ModifierKeys.None),"搜索框内 Delete 不触发便签删除");
            Check(box.HandleKey(Key.Down,ModifierKeys.None) && box.HandleKey(Key.Enter,ModifierKeys.None) && editing==first,"键盘从搜索结果进入列表并编辑");
            Check(box.HandleKey(Key.F,ModifierKeys.Control) && search.SelectedText==search.Text && box.HandleKey(Key.Escape,ModifierKeys.None) && search.Text.Length==0,"Ctrl+F 选中搜索文字，Esc 清空搜索");
            list.SelectAll();
            Check(Field<TextBlock>(box,"selectedCount").Text.Contains("4") && !Field<Button>(box,"copyButton").IsEnabled,"多选显示数量并禁用单条操作");
            box.Close();
            for(int i=0;i<300;i++) notes.Items.Add(new StickyNote { Id="perf"+i, Content="便签 "+i, ColorIndex=i%5 });
            var timer=Stopwatch.StartNew();
            int creates=0,pastes=0,opens=0;
            var shelf=new NoteShelfWindow(notes,delegate { creates++; },delegate { pastes++; },delegate { opens++; },delegate {},delegate {},delegate {},delegate {});
            shelf.Show(); shelf.Width=800; shelf.UpdateLayout();
            Console.WriteLine("302 张卡片首次布局 "+timer.ElapsedMilliseconds+" ms，实际创建 "+Field<Canvas>(shelf,"cards").Children.Count+" 个视图");
            Pump(650);
            SavePreview(shelf,"ReviewShelf");
            var cards=Field<Canvas>(shelf,"cards");
            var view=Field<ScrollViewer>(shelf,"viewport");
            var toolbar=Field<Border>(shelf,"toolbar");
            var accessories=Field<NoteAccessories>(shelf,"accessories");
            var tools=Field<Button[]>(accessories,"tools");
            var env=Field<EnvelopeIcon>(accessories,"envelope");
            var badge=Field<TextBlock>(accessories,"count");
            Field<System.Windows.Threading.DispatcherTimer>(shelf,"pointer").Stop();
            Check(tools.Length==4 && tools.All(b=>b.ToolTip!=null && System.Windows.Automation.AutomationProperties.GetName(b).Length>0),"四个挂件均有悬停提示和辅助功能名称");
            ClickButton(tools[0]); ClickButton(tools[1]); ClickButton(tools[2]); ClickButton(tools[3]);
            Check(creates==1 && pastes==1 && opens==1 && Field<SpringMotion>(shelf,"spring").Target<0,"挂件分别触发新建、粘贴、便签盒和收起");
            shelf.SetExpanded(true);
            Check(badge.Text=="99+" && System.Windows.Automation.AutomationProperties.GetItemStatus(tools[2])=="304 条便签","信封计数超过 99 时缩写，辅助功能保留完整数字");
            Check(NoteShelfWindow.CaptionCorner(new System.Drawing.Rectangle(-1920,0,1920,1080),-130,48,1.5) &&
                !NoteShelfWindow.CaptionCorner(new System.Drawing.Rectangle(-1920,0,1920,1080),-130,60,1.5),"负坐标 150% 缩放下系统按钮区域与挂件点击区分开");
            foreach (var theme in LineTheme.All)
            {
                store.State.Theme=theme.Id;
                shelf.RefreshNotes(); Pump(115);
                Check(env.Source!=null && Field<ClothesClip[]>(accessories,"clips").All(c=>c.Appearance==theme),"信封和夹子匹配主题 · "+theme.Name);
                SavePreview(shelf,"ReviewTools-"+theme.Id);
            }
            store.State.Theme="linen"; shelf.RefreshNotes();
            if (SystemParameters.ClientAreaAnimation)
            {
                Call(accessories,"Hover",2,true); Pump(390);
                Check(env.Expansion>.92,"悬停信封时信纸抽出");
                Call(accessories,"Hover",2,false); Pump(520);
                Check(Math.Abs(env.Expansion)<.02,"离开信封后信纸收回");
            }
            Check(cards.Children.Count>0 && cards.Children.Count<=4,"长列表按可视范围创建卡片");
            foreach (int width in new[]{320,375,529,530,587,640,688,800,1024,1366})
            {
                shelf.Width=width; shelf.SetExpanded(true); Pump(95);
                var window=(FrameworkElement)shelf.Content;
                var controls=toolbar.TransformToAncestor(window).TransformBounds(new Rect(toolbar.RenderSize));
                bool fits=cards.Children.Count>0 && controls.Left>=0 && controls.Right<=width+.5 && controls.Bottom<=shelf.Height+.5;
                Rect last=Rect.Empty;
                foreach(var button in tools)
                {
                    var hit=button.TransformToAncestor(window).TransformBounds(new Rect(button.RenderSize));
                    fits &= hit.Left>=0 && hit.Right<=width+.5 && hit.Top>=40 && hit.Bottom<=shelf.Height && (last.IsEmpty || last.Right<=hit.Left+.1);
                    last=hit;
                }
                foreach(Canvas item in cards.Children)
                {
                    var paper=(Border)item.Children[0];
                    var bounds=paper.TransformToAncestor(window).TransformBounds(new Rect(paper.RenderSize));
                    var clip=view.TransformToAncestor(window).TransformBounds(new Rect(view.RenderSize));
                    fits &= bounds.Left>=clip.Left-.5 && bounds.Right<=clip.Right+.5 && !controls.IntersectsWith(bounds);
                }
                Check(fits,width+" 宽度下卡片和工具栏无重叠、无裁切");
                if(width==375) SavePreview(shelf,"ReviewNarrow");
            }
            shelf.RevealNote(notes.Items.Last()); Pump(180);
            Check(((Canvas)cards.Children[cards.Children.Count-1]).Tag==notes.Items.Last() && !Field<Button>(shelf,"next").IsEnabled,"最后一张便签可见且右箭头禁用");
            shelf.Close();
        }
    }
}
