using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace ScreenLine.Tests
{
    internal static class MultiMonitorChecks
    {
        public static bool Simulating;
        public static WindowsNative.Point Pointer;
        public static Forms.Screen[] Screens;
        public static readonly Dictionary<string, double> Scales = new Dictionary<string, double>();
        public static readonly Dictionary<IntPtr, WindowsNative.Rectangle> Positions = new Dictionary<IntPtr, WindowsNative.Rectangle>();
        static readonly BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly List<string> failures = new List<string>();
        static int checks, scenarios;
        [STAThread]
        public static void Main(string[] arguments)
        {
            Console.OutputEncoding = Encoding.UTF8;
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            application.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs args)
            {
                failures.Add("调度器异常：" + args.Exception); args.Handled = true;
            };
            application.Startup += delegate
            {
                try
                {
                    Simulating = true;
                    var layouts = new[] {
                        new System.Drawing.Rectangle(1920, 0, 2560, 1440),
                        new System.Drawing.Rectangle(-1920, 0, 1920, 1080),
                        new System.Drawing.Rectangle(0, -1200, 1920, 1200),
                        new System.Drawing.Rectangle(0, 1080, 1920, 1080),
                        new System.Drawing.Rectangle(1920, -420, 1080, 1920)
                    };
                    var names = new[] { "右侧副屏", "左侧负坐标副屏", "上方负坐标副屏", "下方副屏", "竖向错位副屏" };
                    if (arguments.Contains("--switch-regression")) Scenario(names[0], layouts[0], 1, false);
                    else
                    {
                        for (int layout = 0; layout < layouts.Length; layout++)
                            foreach (double scale in new[] { 1.0, 1.25, 1.5, 2.0 })
                                Scenario(names[layout], layouts[layout], scale, false);
                        Scenario("顶部任务栏副屏", new System.Drawing.Rectangle(-2560, -300, 2560, 1440), 1.5, true);
                    }
                    Console.WriteLine("多屏验证完成：{0} 个模拟场景，{1} 项断言，{2} 项失败", scenarios, checks, failures.Count);
                    foreach (string failure in failures) Console.WriteLine("未通过：" + failure);
                }
                catch (Exception error) { failures.Add(error.ToString()); Console.WriteLine("验证异常：" + error); }
                finally { application.Shutdown(failures.Count == 0 ? 0 : 1); }
            };
            Environment.ExitCode=application.Run();
        }

        public static Forms.Screen ScreenAtPointer()
        {
            return Screens.FirstOrDefault(screen => screen.Bounds.Contains(Pointer.X, Pointer.Y)) ?? Screens[0];
        }

        public static bool SetWindowPos(IntPtr handle, int x, int y, int width, int height)
        {
            Positions[handle] = new WindowsNative.Rectangle { Left = x, Top = y, Right = x + width, Bottom = y + height };
            return true;
        }

        static Forms.Screen Screen(string name, System.Drawing.Rectangle bounds, System.Drawing.Rectangle work, bool primary)
        {
            var screen = (Forms.Screen)FormatterServices.GetUninitializedObject(typeof(Forms.Screen));
            typeof(Forms.Screen).GetField("bounds", instanceFlags).SetValue(screen, bounds);
            typeof(Forms.Screen).GetField("workingArea", instanceFlags).SetValue(screen, work);
            typeof(Forms.Screen).GetField("deviceName", instanceFlags).SetValue(screen, name);
            typeof(Forms.Screen).GetField("primary", instanceFlags).SetValue(screen, primary);
            object generation = typeof(Forms.Screen).GetProperty("DesktopChangedCount", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null);
            typeof(Forms.Screen).GetField("currentDesktopChangedCount", instanceFlags).SetValue(screen, generation);
            return screen;
        }

        // WPF rounds the simulated width on the physical host, whose DPI may differ from the test display.
        // The target Win32 rectangle is checked separately in exact physical pixels.
        static bool MatchesWidth(Window window, double requested)
        {
            double hostScale = PresentationSource.FromVisual(window).CompositionTarget.TransformToDevice.M11;
            return Math.Abs(window.Width - requested) < .01 ||
                Math.Abs(window.Width * hostScale - Math.Round(requested * hostScale)) < .01;
        }

        static void VerifyNoteShelf(Forms.Screen secondary, double scale, string label)
        {
            var notes = new StickyNoteCollection(new StickyNoteStore(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-data", Guid.NewGuid().ToString("N"))));
            notes.Store.State.DisplayDevice = secondary.DeviceName;
            var window = new NoteShelfWindow(notes, delegate {}, delegate {}, delegate {}, delegate {}, delegate {}, delegate {}, delegate {}) { Opacity = 0 };
            try
            {
                window.Show();
                var handle = new WindowInteropHelper(window).Handle;
                var area = secondary.WorkingArea;
                var rectangle = Positions[handle];
                Check(rectangle.Left == area.Left && rectangle.Top == area.Top && rectangle.Right == area.Right &&
                    rectangle.Bottom - rectangle.Top == (int)Math.Round(220 * scale) && MatchesWidth(window, area.Width / scale),
                    label + "NoteRope 固定副屏实际工作区与 WPF 缩放");
                Check(NoteShelfWindow.CaptionCorner(area,area.Right-1,area.Top+1,scale) &&
                    !NoteShelfWindow.CaptionCorner(area,area.Right-1,area.Top+(int)Math.Ceiling(40*scale),scale),
                    label + "窗口控制区保持可用");
                Check(NoteShelfWindow.NearEdge(secondary.Bounds,area.Left+100,secondary.Bounds.Top,scale) &&
                    !NoteShelfWindow.NearEdge(secondary.Bounds,area.Right-1,secondary.Bounds.Top,scale),
                    label + "悬停触发排除右上角");
                var pinned=new PinnedNoteWindow(notes,new StickyNote { Content="多屏验证" }) { Opacity=0 };
                try
                {
                    pinned.Show();
                    var pin=Positions[new WindowInteropHelper(pinned).Handle];
                    Check(pin.Left>=area.Left && pin.Right<=area.Right && pin.Top>=area.Top && pin.Bottom<=area.Bottom,
                        label + "桌面便签在所选屏幕工作区内");
                }
                finally { pinned.Close(); }
                notes.Store.State.DisplayDevice = "SIM-DISCONNECTED";
                window.PositionOnDisplay();
                Check(Positions[handle].Left==0,label+"已移除的显示器回退到鼠标所在屏幕");
                notes.Store.State.DisplayDevice = "";
                window.PositionOnDisplay();
                Check(Positions[handle].Left == 0 && Positions[handle].Top == 0 && Positions[handle].Right == 1920,
                    label + "NoteRope 恢复跟随鼠标后回到主屏");
            }
            finally { window.Close(); }
        }

        static void Scenario(string name, System.Drawing.Rectangle bounds, double scale, bool topTaskbar)
        {
            scenarios++;
            int before = failures.Count;
            Positions.Clear(); Scales.Clear();
            var main = Screen("SIM-MAIN", new System.Drawing.Rectangle(0, 0, 1920, 1080), new System.Drawing.Rectangle(0, 0, 1920, 1040), true);
            var work = new System.Drawing.Rectangle(bounds.Left, bounds.Top + (topTaskbar ? 48 : 0), bounds.Width, bounds.Height - (topTaskbar ? 48 : 40));
            var secondary = Screen("SIM-SECONDARY", bounds, work, false);
            Screens = new[] { main, secondary }; Scales[main.DeviceName] = 1; Scales[secondary.DeviceName] = scale;
            Pointer = new WindowsNative.Point { X = 600, Y = 400 };
            string label = name + " " + scale * 100 + "%：";
            VerifyNoteShelf(secondary, scale, label);
            Console.WriteLine(label+(before==failures.Count ? "通过" : "失败"));
        }

        static void Check(bool condition, string message)
        {
            checks++;
            if (!condition) { failures.Add(message); Console.WriteLine("未通过：" + message); }
        }
    }
}
