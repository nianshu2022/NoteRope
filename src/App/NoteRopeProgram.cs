using System;
using System.Windows;

namespace ScreenLine
{
    internal static class NoteRopeProgram
    {
        [STAThread]
        public static void Main(string[] args)
        {
            bool first;
            string name = @"Local\NoteRope.StickyNotes" + StickyNoteStore.TestId;
            using (var showBox = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, name + ".ShowBox"))
            using (var instance = new System.Threading.Mutex(true, name, out first))
            {
                if (!first) { showBox.Set(); return; }
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                NoteRopeController controller = null;
                app.Startup += delegate {
                    try { controller = new NoteRopeController(); }
                    catch (Exception error)
                    {
                        MessageBox.Show("便签数据无法打开，原文件已保留：" + error.Message,
                            "NoteRope", MessageBoxButton.OK, MessageBoxImage.Error);
                        app.Shutdown();
                    }
                };
                app.Exit += delegate { if (controller != null) controller.Dispose(); };
                var listener=System.Threading.ThreadPool.RegisterWaitForSingleObject(showBox,delegate {
                    app.Dispatcher.BeginInvoke(new Action(delegate { if(controller!=null) controller.ShowBox(); }));
                }, null, System.Threading.Timeout.Infinite,false);
                try { app.Run(); } finally { listener.Unregister(null); }
            }
        }
    }
}
