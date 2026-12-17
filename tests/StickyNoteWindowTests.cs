using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ScreenLine.Tests
{
    internal static partial class StickyNoteWindowTests
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr handle, int message, IntPtr w, IntPtr l);
        static int assertions;
        static void Check(bool value, string name) { assertions++; if (!value) throw new Exception("失败：" + name); Console.WriteLine("通过：" + name); }
        static T Field<T>(object owner, string name) where T : class { return (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner); }
        static void Pump(int milliseconds)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
            timer.Tick += delegate { timer.Stop(); frame.Continue = false; };
            timer.Start(); Dispatcher.PushFrame(frame);
        }
        static void ClickButton(Button button)
        {
            if (button == null) throw new Exception("找不到目标按钮");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        static void Call(object owner, string name, params object[] args) { owner.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, args); }
        static string SavePreview(Window window, string name = null)
        {
            var view=(FrameworkElement)VisualTreeHelper.GetChild(window,0);
            int width = Math.Max(1, (int)Math.Ceiling(view.ActualWidth)), height = Math.Max(1, (int)Math.Ceiling(view.ActualHeight));
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32); bitmap.Render(view);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, (name ?? window.GetType().Name) + ".png");
            using (var stream = File.Create(path)) encoder.Save(stream);
            return path;
        }
        sealed class ImeComposition : System.Windows.Input.TextComposition
        {
            public ImeComposition(TextBox target) : base(System.Windows.Input.InputManager.Current,target,"",
                System.Windows.Input.TextCompositionAutoComplete.Off) { }
            public void Compose(string value) { CompositionText=value; }
            public void Commit(string value) { CompositionText=""; Text=value; }
        }
        static void PressCard(Border card, int count)
        {
            var e=new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,
                Environment.TickCount,System.Windows.Input.MouseButton.Left) { RoutedEvent=UIElement.MouseLeftButtonDownEvent };
            typeof(System.Windows.Input.MouseButtonEventArgs).GetProperty("ClickCount").SetValue(e,count,null);
            card.RaiseEvent(e);
        }
        [STAThread]
        public static int Main()
        {
            string root = Path.Combine(Path.GetTempPath(), "NoteRope-ui-tests-" + Guid.NewGuid().ToString("N"));
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try
            {
                var notes = new StickyNoteCollection(new StickyNoteStore(root));
                var note = notes.Create("第一行\n第二行"); var other = notes.Create("另一张便签");
                StickyNote edited = null, pinned = null, rehang = null;
                var box = new NoteBoxWindow(notes, delegate { }, delegate { }, n => edited = n, delegate { }, n => pinned = n, items => { rehang = items[0]; notes.SetPlacements(items,NotePlacement.Rope); });
                box.Show(); Pump(100);
                var search = Field<TextBox>(box, "search"); var list = Field<ListBox>(box, "list"); var count = Field<TextBlock>(box, "count"); var empty = Field<TextBlock>(box, "empty");
                Check(list.Items.Count == 2 && count.Text.Contains("2"), "便签盒显示便签列表与总数");
                Check(list.ItemTemplate != null && list.ItemContainerStyle != null, "列表使用摘要模板与自定义选择样式");
                Console.WriteLine("便签盒预览图：" + SavePreview(box));
                search.Text = "第二行"; Pump(50);
                Check(list.Items.Count == 1 && Object.ReferenceEquals(list.Items[0], note) && count.Text.Contains("1"), "便签搜索同步过滤结果计数");
                search.Text = "不存在的内容"; Pump(50);
                Check(list.Items.Count == 0 && empty.Visibility == Visibility.Visible, "无匹配结果显示空状态");
                search.Text = ""; Pump(50); list.SelectedItem = note;
                Call(box, "EditSelected");
                Check(Object.ReferenceEquals(edited, note), "列表编辑按钮打开当前选中便签");
                notes.SetPlacement(note,NotePlacement.Box); notes.SetPlacement(other,NotePlacement.Desktop);
                ClickButton(Field<Button>(box,"waiting")); list.SelectAll();
                Check(list.SelectedItems.Count==2 && !Field<Button>(box,"editButton").IsEnabled, "待挂筛选允许多选且禁止误编辑");
                int saves=0;
                notes.Changed+=delegate { saves++; };
                ClickButton(Field<Button>(box,"rehangButton"));
                Check(saves==1 && new StickyNoteStore(root).State.Notes.All(n=>n.Placement==NotePlacement.Rope),"多选挂回只提交一次、整批落盘");
                Check(list.Items.Count==0 && notes.Items.All(x=>x.Placement==NotePlacement.Rope),"待挂多选挂回后列表同步清空");
                rehang=null;
                box.Close();

                var editor = new StickyNoteWindow(notes, note); editor.Show(); Pump(100);
                var editorText = Field<TextBox>(editor, "text"); var editorStatus = Field<TextBlock>(editor, "status");
                Check(editorText.AcceptsReturn && editorText.Text == "第一行\n第二行", "编辑窗保留多行文本并允许换行");
                Check(editor.Background is SolidColorBrush && editorText.Background == Brushes.Transparent, "编辑区使用淡纸色面板而非整片便签底色");
                editorText.Text = "自动保存内容\n第二行"; Pump(700);
                Check(note.Content == editorText.Text && editorStatus.Text == "已保存", "编辑内容经过防抖自动保存并更新状态");
                Console.WriteLine("编辑窗预览图：" + SavePreview(editor));
                using (var locked = new FileStream(Path.Combine(root,"notes.json"),FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    editorText.Text = "无法保存的草稿";
                    editor.Close();
                    Check(editor.IsVisible && editorText.Text == "无法保存的草稿" && editorStatus.Text.Contains("失败") && File.Exists(Path.Combine(root,"error.log")),
                        "写入失败显示重试提示、记录日志并保留窗口");
                }
                Check(editor.TrySave() && new StickyNoteStore(root).State.Notes.Single(x=>x.Id==note.Id).Content=="无法保存的草稿", "解除文件锁后重试成功");
                Check(System.Windows.Input.InputMethod.GetIsInputMethodEnabled(editorText) && editorText.AcceptsReturn, "编辑框启用输入法和换行");
                editorText.Focus(); editorText.CaretIndex=editorText.Text.Length;
                var composition=new ImeComposition(editorText);
                System.Windows.Input.TextCompositionManager.StartComposition(composition);
                composition.Compose("zhongwen");
                System.Windows.Input.TextCompositionManager.UpdateComposition(composition);
                composition.Commit("中文");
                System.Windows.Input.TextCompositionManager.CompleteComposition(composition);
                Pump(450);
                Check(editorText.Text.EndsWith("中文") && note.Content==editorText.Text,"WPF 组合输入提交中文后自动保存");
                editorText.Text = "立即关闭时保存";
                editor.Close(); Pump(50);
                Check(new StickyNoteStore(root).State.Notes.Single(x => x.Id == note.Id).Content == "立即关闭时保存", "防抖尚未触发时关闭窗口仍写入磁盘");

                var pinWindow = new PinnedNoteWindow(notes, note); pinWindow.Show(); Pump(100);
                var pinText = Field<TextBox>(pinWindow, "text"); pinText.Text = "桌面便签已编辑"; Pump(700);
                Check(note.Content == "桌面便签已编辑", "桌面置顶便签自动保存编辑");
                Check(pinWindow.Topmost && pinWindow.WindowStyle==WindowStyle.None,"桌面便签无边框且始终置顶");
                Console.WriteLine("桌面便签预览图：" + SavePreview(pinWindow));
                var back = Field<Button>(pinWindow, "rehangButton");
                ClickButton(back); Pump(50);
                Check(Object.ReferenceEquals(rehang, null) && pinWindow.IsVisible, "无协调器订阅时挂回按钮保持窗口打开");
                var handler = typeof(PinnedNoteWindow).GetEvent("Rehang");
                Action rehangAction = delegate { rehang = note; };
                handler.AddEventHandler(pinWindow, rehangAction);
                ClickButton(back); Pump(50);
                Check(Object.ReferenceEquals(rehang, note), "置顶便签挂回按钮发出事件");
                pinWindow.Close();

                // Avoid competing with a running copy for its regular Ctrl+Alt+T shortcut.
                var isolatedStore=new StickyNoteStore(root);
                isolatedStore.State.ToggleKey=0x87; // F24
                using (var controller = new NoteRopeController(isolatedStore))
                {
                    var collection = Field<StickyNoteCollection>(controller, "notes");
                    var shelf=Field<NoteShelfWindow>(controller,"shelf");
                    Call(controller,"NewNote","");
                    var managedNote = collection.Items.First();
                    var cards=Field<Canvas>(shelf,"cards");
                    Check(managedNote.Content=="" && cards.Children.Count==3,"新建空白便签出现在绳子上");
                    Pump(580);
                    Console.WriteLine("便签绳预览图：" + SavePreview(shelf));
                    var toolbar=Field<Border>(shelf,"toolbar");
                    var viewport=Field<ScrollViewer>(shelf,"viewport");
                    Check(viewport.Margin.Right>toolbar.ActualWidth && toolbar.Margin.Top>=40,"工具栏与便签分区且避开系统按钮");
                    var shelfHandle=new System.Windows.Interop.WindowInteropHelper(shelf).Handle;
                    var area=WindowsNative.ScreenAtPointer().WorkingArea;
                    WindowsNative.Rectangle bounds;
                    Check(WindowsNative.GetWindowRect(shelfHandle,out bounds) && bounds.Left==area.Left &&
                        bounds.Right==area.Right && bounds.Top==area.Top,"实际便签绳与当前屏幕工作区对齐");
                    var editorBefore=Field<System.Collections.Generic.Dictionary<string,StickyNoteWindow>>(controller,"editors")[managedNote.Id];
                    var focused=Field<TextBox>(editorBefore,"text");
                    if (!shelf.ShortcutAvailable) Console.WriteLine("系统快捷键被占用，直接向测试窗口投递快捷键消息");
                    {
                        shelf.SetExpanded(true);
                        editorBefore.Activate();
                        focused.Focus(); Pump(80);
                        Check(focused.IsKeyboardFocused,"快捷键验证前编辑区已取得焦点");
                        Check(PostMessage(shelfHandle,0x0312,new IntPtr(31),new IntPtr((0x87<<16)|3)),"投递便签绳显隐快捷键");
                        Pump(100);
                        Check(Field<SpringMotion>(shelf,"spring").Target<0 && focused.IsKeyboardFocused,"快捷键收起绳子时保留编辑焦点");
                        PostMessage(shelfHandle,0x0312,new IntPtr(31),new IntPtr((0x87<<16)|3)); Pump(100);
                        Check(Field<SpringMotion>(shelf,"spring").Target==0 && focused.IsKeyboardFocused,"快捷键展开后可继续输入");
                    }
                    var savedClipboard=System.Windows.Forms.Clipboard.GetDataObject();
                    uint sequence=0;
                    try
                    {
                        string sample="完整中文\r\n第二行" + new string('a',450);
                        var source=collection.Items.Last();
                        collection.UpdateContent(source,sample);
                        var sourceCard=(Border)((Canvas)cards.Children[cards.Children.Count-1]).Children[0];
                        PressCard(sourceCard,1); Pump(System.Windows.Forms.SystemInformation.DoubleClickTime+120);
                        sequence=WindowsNative.GetClipboardSequenceNumber();
                        Check(System.Windows.Forms.Clipboard.GetText()==sample,"单击卡片复制完整多行正文");
                        Call(controller,"PasteNote");
                        var pasted=collection.Items.First();
                        Check(pasted.Content==sample && pasted.Id!=source.Id && pasted.Placement==NotePlacement.Rope,"显式粘贴创建独立便签并挂上");
                        collection.Delete(pasted);
                        System.Windows.Forms.Clipboard.SetText("   ");
                        sequence=WindowsNative.GetClipboardSequenceNumber();
                        Call(controller,"PasteNote");
                        Check(collection.Items.Count==3,"空白剪贴板不生成记录");
                        PressCard(sourceCard,1); PressCard(sourceCard,2); Pump(System.Windows.Forms.SystemInformation.DoubleClickTime+120);
                        var active=Field<System.Collections.Generic.Dictionary<string,StickyNoteWindow>>(controller,"editors");
                        Check(active.ContainsKey(source.Id) && WindowsNative.GetClipboardSequenceNumber()==sequence,"双击只打开编辑器，保留剪贴板");
                        active[source.Id].Close();
                    }
                    finally
                    {
                        if (sequence!=0 && WindowsNative.GetClipboardSequenceNumber()==sequence)
                        {
                            if(savedClipboard==null) System.Windows.Forms.Clipboard.Clear();
                            else System.Windows.Forms.Clipboard.SetDataObject(savedClipboard,true,5,30);
                        }
                    }
                    var firstCard=(Border)((Canvas)cards.Children[0]).Children[0];
                    var remove=firstCard.ContextMenu.Items.OfType<MenuItem>().Single(i=>(string)i.Header=="取下到便签盒");
                    remove.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Check(managedNote.Placement==NotePlacement.Box && cards.Children.Count==2,"右键取下进入待挂列表");
                    Call(controller,"Rehang",managedNote);
                    for(int i=0;i<24;i++) collection.Create("长列表 "+i);
                    Pump(100); Call(shelf,"Scroll",1); Pump(100);
                    Check(viewport.HorizontalOffset>0 && ((Canvas)cards.Children[0]).Tag==collection.Items[1],"超过 24 张便签可滚动浏览");
                    shelf.RevealNote(collection.Items.Last()); Pump(100);
                    Check(((Canvas)cards.Children[cards.Children.Count-1]).Tag==collection.Items.Last(),"挂回较早的便签时自动滚动到对应卡片");
                    Check(NoteShelfWindow.NearEdge(new System.Drawing.Rectangle(-1920,-200,1920,1080),-800,-197,1.5) &&
                        !NoteShelfWindow.NearEdge(new System.Drawing.Rectangle(-1920,-200,1920,1080),-150,-200,1.5),"负坐标和 150% 缩放下避开右上角");
                    var tray=Field<System.Windows.Forms.NotifyIcon>(controller,"tray");
                    var themes=tray.ContextMenu.MenuItems.Cast<System.Windows.Forms.MenuItem>().Single(i=>i.Text=="绳子和夹子");
                    themes.MenuItems[4].PerformClick();
                    Check(((ClothesClip)((Canvas)cards.Children[0]).Children[1]).Appearance.Id=="graphite" && new StickyNoteStore(root).State.Theme=="graphite","托盘切换绳夹主题并保存");
                    Call(controller,"ShowBox"); var firstBox=Field<NoteBoxWindow>(controller,"box");
                    Call(controller,"ShowBox");
                    Check(Object.ReferenceEquals(firstBox,Field<NoteBoxWindow>(controller,"box")),"便签盒重复打开复用窗口");
                    firstBox.Close();
                    Call(controller, "Edit", managedNote); Call(controller, "Edit", managedNote);
                    var editors = Field<System.Collections.Generic.Dictionary<string, StickyNoteWindow>>(controller, "editors");
                    var pins = Field<System.Collections.Generic.Dictionary<string, PinnedNoteWindow>>(controller, "pins");
                    Check(editors.Count == 1, "同一便签重复编辑复用一个窗口");
                    Field<TextBox>(editors[managedNote.Id], "text").Text = "切换到桌面前的未保存内容";
                    Call(controller, "Pin", managedNote); Call(controller, "Pin", managedNote); Call(controller, "Edit", managedNote);
                    Check(editors.Count == 0 && pins.Count == 1 && managedNote.Content == "切换到桌面前的未保存内容", "置顶前保存并关闭旧编辑器且复用桌面窗口");
                    Field<TextBox>(pins[managedNote.Id], "text").Text = "退出前最后输入";
                    Check(controller.SaveAll() && new StickyNoteStore(root).State.Notes.Single(x => x.Id == managedNote.Id).Content == "退出前最后输入", "应用退出前刷新待保存内容");
                    Call(controller, "Rehang", managedNote);
                    Check(pins.Count == 0 && managedNote.Placement == NotePlacement.Rope, "挂回成功后关闭桌面窗口");
                    Call(controller, "Edit", managedNote);
                    Field<TextBox>(editors[managedNote.Id], "text").Text = "删除前尚未保存";
                    collection.Delete(managedNote); Pump(450);
                    Check(editors.Count == 0 && !collection.Items.Contains(managedNote), "删除便签同步关闭编辑器且停止待保存定时器");
                }
                ReviewViews(Path.Combine(root, "review"));
                ReviewMotion(Path.Combine(root, "motion"));
                Console.WriteLine("便签窗口测试：" + assertions + " 项断言通过"); return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
            finally { app.Shutdown(); try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch { } }
        }
    }
}
