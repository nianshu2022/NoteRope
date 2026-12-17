using System;
using System.Runtime.InteropServices;
using System.Text;
using Forms = System.Windows.Forms;

namespace ScreenLine
{
    internal static class WindowsNative
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        public struct Rectangle { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] public static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Rectangle rectangle);
        [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr window, IntPtr region);
        [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
        [DllImport("gdi32.dll")] static extern bool PtInRegion(IntPtr region, int x, int y);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
        [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder name, int length);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr window);
        delegate bool WindowEnumerator(IntPtr window, IntPtr parameter);
        [DllImport("user32.dll")] static extern bool EnumWindows(WindowEnumerator callback, IntPtr parameter);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr window, int index, int value);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr window, string name, IntPtr value);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point point, uint flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
        [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr window, int id);
        public static Point Cursor() { Point point; GetCursorPos(out point); return point; }

        public static Forms.Screen[] Screens { get { return Forms.Screen.AllScreens; } }

        public static Forms.Screen ScreenAtPointer()
        {
            var point = Cursor();
            return Forms.Screen.FromPoint(new System.Drawing.Point(point.X, point.Y));
        }

        public static double MonitorScale(Forms.Screen screen)
        {
            var point = new Point { X = screen.Bounds.Left + screen.Bounds.Width / 2, Y = screen.Bounds.Top + screen.Bounds.Height / 2 };
            uint x, y;
            return GetDpiForMonitor(MonitorFromPoint(point, 2), 0, out x, out y) == 0 ? x / 96.0 : 1;
        }

        public static void PrepareOverlay(IntPtr window)
        {
            // 透明动效覆盖屏幕时仍是叠加层，避免任务栏将其当作全屏应用。
            SetProp(window, "NonRudeHWND", new IntPtr(1));
            SetWindowLong(window, -20, GetWindowLong(window, -20) | 0x08000000 | 0x80);
        }

        public static void PassMouse(IntPtr window, bool pass)
        {
            int before = GetWindowLong(window, -20);
            int after = pass ? before | 0x20 : before & ~0x20;
            if (after != before) SetWindowLong(window, -20, after);
        }

        public static bool OverCaptionButtons(Forms.Screen screen, Point cursor, IntPtr overlay)
        {
            double scale = MonitorScale(screen);
            var bounds = screen.Bounds;
            var work = screen.WorkingArea;
            if (cursor.X < Math.Min(bounds.Right, work.Right) - 150 * scale || cursor.X >= bounds.Right
                || cursor.Y < bounds.Top || cursor.Y >= Math.Max(bounds.Top, work.Top) + 40 * scale) return false;
            Rectangle rect = new Rectangle();
            bool found = false;
            EnumWindows(delegate(IntPtr window, IntPtr parameter)
            {
                if (window == overlay || window == GetShellWindow() || !IsWindowVisible(window) || IsIconic(window)
                    || (GetWindowLong(window, -20) & 0x20) != 0) return true;
                int cloaked;
                if (DwmGetWindowAttribute(window, 14, out cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
                Rectangle candidate;
                if (!GetWindowRect(window, out candidate) || cursor.X < candidate.Left || cursor.X >= candidate.Right
                    || cursor.Y < candidate.Top || cursor.Y >= candidate.Bottom) return true;
                // 不规则浮窗的外接矩形可能盖住按钮，但其实际窗口区域并不挡住落点。
                IntPtr region = CreateRectRgn(0, 0, 0, 0);
                if (region != IntPtr.Zero)
                {
                    try
                    {
                        if (GetWindowRgn(window, region) != 0 && !PtInRegion(region, cursor.X - candidate.Left, cursor.Y - candidate.Top)) return true;
                    }
                    finally { DeleteObject(region); }
                }
                var name = new StringBuilder(128);
                GetClassName(window, name, name.Capacity);
                string type = name.ToString();
                if (type == "WorkerW" || type == "Progman" || type.StartsWith("Shell_")) return true;
                rect = candidate; found = true;
                return false;
            }, IntPtr.Zero);
            if (!found) return false;
            if (rect.Left > work.Left || rect.Top > work.Top || rect.Right < work.Right || rect.Bottom < work.Bottom) return false;
            if (rect.Right > bounds.Right + 16 * scale || rect.Right <= bounds.Left || rect.Top >= bounds.Bottom
                || rect.Right - rect.Left < 280 * scale || rect.Bottom - rect.Top < 80 * scale) return false;
            double right = Math.Min(rect.Right, bounds.Right), top = Math.Max(rect.Top, bounds.Top);
            return cursor.X >= right - 150 * scale && cursor.X < right && cursor.Y >= top && cursor.Y < top + 40 * scale;
        }

        public static bool FullScreen(Forms.Screen screen, IntPtr overlay)
        {
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || foreground == overlay || foreground == GetShellWindow()) return false;
            var name = new StringBuilder(128);
            GetClassName(foreground, name, name.Capacity);
            string type = name.ToString();
            if (type == "WorkerW" || type == "Progman" || type.StartsWith("Shell_")) return false;
            Rectangle rectangle;
            if (!GetWindowRect(foreground, out rectangle)) return false;
            var bounds = screen.Bounds;
            return rectangle.Left <= bounds.Left && rectangle.Top <= bounds.Top && rectangle.Right >= bounds.Right && rectangle.Bottom >= bounds.Bottom;
        }
    }
}
