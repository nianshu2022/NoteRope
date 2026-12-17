using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using Forms = System.Windows.Forms;

namespace ScreenLine
{
    internal sealed class NoteRopeController : IDisposable
    {
        readonly StickyNoteCollection notes;
        readonly StickyNoteStore store;
        readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
        readonly System.Drawing.Icon trayIcon;
        readonly Dictionary<string, StickyNoteWindow> editors = new Dictionary<string, StickyNoteWindow>();
        readonly Dictionary<string, PinnedNoteWindow> pins = new Dictionary<string, PinnedNoteWindow>();
        readonly Dictionary<string,NoteFlight> flights=new Dictionary<string,NoteFlight>();
        NoteShelfWindow shelf; NoteBoxWindow box; bool disposed;
        public NoteRopeController() : this(new StickyNoteStore(StickyNoteStore.DefaultRoot)) { }
        string RunKey { get { return String.IsNullOrEmpty(StickyNoteStore.TestId) ? @"Software\Microsoft\Windows\CurrentVersion\Run" : @"Software\NoteRope-Test-" + StickyNoteStore.TestId + @"\Run"; } }
        string StartupCommand { get { return "\"" + Forms.Application.ExecutablePath + "\""; } }
        void SetupMenu()
        {
            var menu = new Forms.ContextMenu();
            menu.MenuItems.Add("新建便签", delegate { NewNote(""); });
            menu.MenuItems.Add("粘贴成便签", delegate { PasteNote(); });
            menu.MenuItems.Add("打开便签盒", delegate { ShowBox(); });
            menu.MenuItems.Add("-");
            menu.MenuItems.Add("显示/隐藏便签绳" + (shelf.ShortcutAvailable ? "    " + shelf.ShortcutName : "（快捷键被占用）"), delegate { ToggleShelf(); });
            var hover = menu.MenuItems.Add("鼠标移至顶部时展开");
            hover.Click += delegate { ChangeSetting(delegate { store.State.RevealOnTopHover = !store.State.RevealOnTopHover; }, delegate { store.State.RevealOnTopHover = !store.State.RevealOnTopHover; }); };
            var themes = menu.MenuItems.Add("绳子和夹子");
            foreach (var theme in LineTheme.All)
            {
                var option = themes.MenuItems.Add(theme.Name, delegate {
                    string old = store.State.Theme;
                    ChangeSetting(delegate { store.State.Theme = theme.Id; }, delegate { store.State.Theme = old; });
                });
                option.RadioCheck = true;
            }
            var displays = menu.MenuItems.Add("显示器");
            var startup = menu.MenuItems.Add("登录时启动");
            startup.Click += delegate {
                try
                {
                    using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey))
                    {
                        if ((string)key.GetValue("NoteRope") == StartupCommand) key.DeleteValue("NoteRope", false);
                        else key.SetValue("NoteRope", StartupCommand);
                    }
                }
                catch (Exception e) { Notice("无法更改登录启动设置：" + e.Message); }
            };
            menu.Popup += delegate {
                hover.Checked = store.State.RevealOnTopHover;
                foreach (Forms.MenuItem option in themes.MenuItems) option.Checked = LineTheme.All[option.Index].Id == store.State.Theme;
                displays.MenuItems.Clear();
                foreach (var device in new[] { "" }.Concat(WindowsNative.Screens.Select(screen => screen.DeviceName)))
                {
                    var option = displays.MenuItems.Add(device == "" ? "跟随鼠标" : device, delegate {
                        string old = store.State.DisplayDevice;
                        ChangeSetting(delegate { store.State.DisplayDevice = device; }, delegate { store.State.DisplayDevice = old; });
                        shelf.PositionOnDisplay();
                    });
                    option.Checked = store.State.DisplayDevice == device;
                    option.RadioCheck = true;
                }
                startup.Checked = (string)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\" + RunKey, "NoteRope", null) == StartupCommand;
            };
            menu.MenuItems.Add("-");
            menu.MenuItems.Add("退出", delegate { if (SaveAll()) Application.Current.Shutdown(); });
            tray.ContextMenu = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ToggleShelf(); };
            if (!shelf.ShortcutAvailable && String.IsNullOrEmpty(StickyNoteStore.TestId)) Notice("显隐快捷键被占用，可从托盘显示或隐藏便签绳。");
        }
        void ChangeSetting(Action change, Action undo)
        {
            change();
            try { notes.Save(); }
            catch (Exception e) { undo(); Notice("设置保存失败：" + e.Message); }
        }
        internal NoteRopeController(StickyNoteStore noteStore)
        {
            store = noteStore; notes = new StickyNoteCollection(store); notes.Changed += Refresh;
            using (var iconStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("NoteRope.Icon")) trayIcon = new System.Drawing.Icon(iconStream);
            tray.Icon = trayIcon; tray.Text = "NoteRope · 便签绳";
            Application.Current.SessionEnding += delegate(object sender, SessionEndingCancelEventArgs e) { if (!SaveAll()) e.Cancel = true; };
            Application.Current.Exit += delegate { Dispose(); };
            Application.Current.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e) { try { store.Log(e.Exception); } catch { } MessageBox.Show("便签绳遇到问题：" + e.Exception.Message, "NoteRope"); e.Handled = true; };
            shelf = CreateShelf(); shelf.Show(); SetupMenu();
            foreach (var note in notes.Items.Where(n => n.Placement == NotePlacement.Desktop).ToArray()) Pin(note);
        }
        NoteShelfWindow CreateShelf()
        {
            var window = new NoteShelfWindow(notes, NewNote, PasteNote, ShowBox, Copy, Edit, Pin, ToggleShelf);
            window.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) {
                if (!disposed && !SaveAll()) e.Cancel = true;
            };
            window.Closed += delegate {
                shelf = null;
                if (!disposed) Application.Current.Dispatcher.BeginInvoke(new Action(Application.Current.Shutdown));
            };
            return window;
        }

        void StopFlight(string id)
        {
            NoteFlight flight;
            if (flights.TryGetValue(id,out flight)) flight.Finish(false);
        }
        NoteFrame Snapshot(FrameworkElement element)
        {
            try { return NoteFrame.Take(element); }
            catch (Exception error) { try { store.Log(error); } catch { } return null; }
        }
        void Fly(string id, NoteFrame source, FrameworkElement target, Action landed)
        {
            if (source==null || disposed || flights.Count>=6) return;
            StopFlight(id);
            NoteFlight flight=null;
            try
            {
                flight=new NoteFlight(source,target);
                flights[id]=flight;
                flight.Closed+=delegate { flights.Remove(id); };
                if (landed!=null) flight.Arrived+=landed;
                flight.Play();
            }
            catch (Exception error)
            {
                if (flight!=null) flight.Finish(false);
                try { store.Log(error); } catch { }
            }
        }
        void Refresh()
        {
            // Changed is sent only after a successful commit. The old visuals
            // are still present here, so failed deletions never start a fall.
            var remaining=new HashSet<string>(notes.Items.Select(n=>n.Id));
            if (shelf != null)
            {
                foreach (var removed in shelf.RemovedCards(remaining).Take(6))
                {
                    StopFlight(removed.Id);
                    Fly(removed.Id,Snapshot(shelf.Paper(removed,true)),null,null);
                }
                shelf.RefreshNotes();
            }

            foreach (var id in editors.Keys.Where(id => !remaining.Contains(id)).ToArray()) editors[id].CloseDeleted();
            foreach (var id in pins.Keys.Where(id => !remaining.Contains(id)).ToArray())
            {
                StopFlight(id);
                var origin=flights.Count<6 ? Snapshot(pins[id]) : null;
                pins[id].CloseDeleted();
                Fly(id,origin,null,null);
            }
            // The box refreshes after the controller. Only use rows still on screen
            // and avoid a second animation for a pinned or hanging note.
            if (box!=null && box.IsVisible && box.WindowState!=WindowState.Minimized &&
                flights.Count<6 && SystemParameters.ClientAreaAnimation)
            {
                foreach (var note in box.RemovedRows(remaining))
                {
                    if (flights.Count>=6) break;
                    if (!flights.ContainsKey(note.Id)) Fly(note.Id,Snapshot(box.Row(note)),null,null);
                }
            }
        }
        void ToggleShelf() { if (shelf == null) { shelf = CreateShelf(); shelf.Show(); } else shelf.Toggle(); }
        void NewNote(string content) { try { Edit(notes.Create(content)); } catch (Exception e) { Notice("便签保存失败：" + e.Message); } }
        void PasteNote()
        {
            string content;
            try
            {
                var data = Forms.Clipboard.GetDataObject();
                content = data == null ? null : data.GetData(Forms.DataFormats.UnicodeText, true) as string;
            }
            catch (Exception) { Notice("暂时无法读取剪贴板，请稍后重试"); return; }
            if (String.IsNullOrWhiteSpace(content)) { Notice("剪贴板没有可粘贴的文字"); return; }
            NewNote(content);
        }
        void Copy(StickyNote note)
        {
            try
            {
                StickyNoteWindow editor;
                PinnedNoteWindow pinned;
                if (editors.TryGetValue(note.Id, out editor) && !editor.TrySave()) return;
                if (pins.TryGetValue(note.Id, out pinned) && !pinned.TrySave()) return;
                if (String.IsNullOrEmpty(note.Content))
                {
                    Notice("空白便签没有可复制的文字");
                    return;
                }
                var data = new Forms.DataObject(Forms.DataFormats.UnicodeText, note.Content);
                Forms.Clipboard.SetDataObject(data, true, 5, 30);
                Notice("已复制便签");
            }
            catch (Exception e) { Notice("复制失败：" + e.Message); }
        }

        void Edit(StickyNote note)
        {
            PinnedNoteWindow pinned;
            if (pins.TryGetValue(note.Id, out pinned))
            {
                StopFlight(note.Id);
                pinned.FocusNote();
                return;
            }
            StickyNoteWindow editor;
            if (editors.TryGetValue(note.Id, out editor))
            {
                if (editor.WindowState == WindowState.Minimized) editor.WindowState = WindowState.Normal;
                editor.Activate();
                return;
            }
            editor = new StickyNoteWindow(notes, note);
            editors[note.Id] = editor;
            editor.Closed += delegate { editors.Remove(note.Id); };
            editor.Show();
        }

        void Pin(StickyNote n)
        {
            PinnedNoteWindow w;
            if (pins.TryGetValue(n.Id, out w)) { w.FocusNote(); return; }
            StickyNoteWindow editor;
            if (editors.TryGetValue(n.Id, out editor) && !editor.TrySave()) return;
            StopFlight(n.Id);
            var origin=shelf==null ? null : Snapshot(shelf.Paper(n,true));
            if (origin==null && box!=null && n.Placement!=NotePlacement.Desktop) origin=Snapshot(box.Row(n));
            try { notes.SetPlacement(n, NotePlacement.Desktop); } catch (Exception e) { Notice(e.Message); return; }
            if (editor != null) editor.Close();
            w = new PinnedNoteWindow(notes, n, pins.Count); pins[n.Id] = w;
            w.Rehang += delegate { Rehang(n); };
            w.Closed += delegate { StopFlight(n.Id); pins.Remove(n.Id); };
            w.PreviewKeyDown += delegate(object sender, KeyEventArgs args) {
                if (args.Key == Key.System && args.SystemKey == Key.F4 && Keyboard.Modifiers == ModifierKeys.Alt)
                {
                    args.Handled = true;
                    Rehang(n);
                }
            };
            w.Show();
            if (origin!=null)
            {
                w.UpdateLayout();
                Fly(n.Id,origin,w,null);
            }
        }
        void Rehang(StickyNote note) { RehangMany(new[] { note }); }

        void RehangMany(StickyNote[] items)
        {
            if (items.Length==0) return;
            var windows=items.Where(n=>pins.ContainsKey(n.Id)).Select(n=>pins[n.Id]).ToArray();
            foreach (var window in windows) if (!window.TrySave()) return;
            var origins=new Dictionary<StickyNote,NoteFrame>();
            foreach (var item in items.Take(6))
            {
                StopFlight(item.Id);
                PinnedNoteWindow pin;
                FrameworkElement from=pins.TryGetValue(item.Id,out pin) ? (FrameworkElement)pin : box==null ? null : box.Row(item);
                if (from!=null) origins[item]=Snapshot(from);
            }
            try { notes.SetPlacements(items,NotePlacement.Rope); }
            catch (Exception error) { Notice("便签挂回失败："+error.Message); return; }
            foreach (var window in windows) window.Close();
            if (shelf != null)
            {
                shelf.PrepareLanding(items[0]);
                foreach (var pair in origins)
                {
                    var note=pair.Key;
                    var paper=shelf.Paper(note,false);
                    if (paper!=null && pair.Value!=null) Fly(note.Id,pair.Value,paper,delegate { if (shelf!=null) shelf.Land(note); });
                }
            }
        }

        internal bool SaveAll()
        {
            bool saved = true;
            foreach (var editor in editors.Values.ToArray()) saved &= editor.TrySave();
            foreach (var pin in pins.Values.ToArray()) saved &= pin.TrySave();
            return saved;
        }

        internal void ShowBox()
        {
            if (disposed) return;
            if (box != null)
            {
                if (box.WindowState == WindowState.Minimized) box.WindowState = WindowState.Normal;
                box.Activate();
                return;
            }
            box = new NoteBoxWindow(notes, NewNote, PasteNote, Edit, Copy, Pin, RehangMany);
            box.Closed += delegate { box = null; };
            box.Show();
        }

        void Notice(string message)
        {
            tray.BalloonTipTitle = "NoteRope";
            tray.BalloonTipText = message;
            tray.ShowBalloonTip(2500);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var flight in flights.Values.ToArray()) flight.Finish(false);
            notes.Changed -= Refresh;
            tray.Visible = false;
            tray.Dispose();
            trayIcon.Dispose();
            foreach (var editor in editors.Values.ToArray()) editor.Close();
            foreach (var pin in pins.Values.ToArray()) pin.Close();
            if (box != null) box.Close();
            if (shelf != null) shelf.Close();
        }
    }
}
