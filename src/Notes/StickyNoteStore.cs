using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace ScreenLine
{
    internal sealed class StickyNoteStore
    {
        public static readonly string TestId = Environment.GetEnvironmentVariable("NOTEROPE_TEST_ID");
        public static string DefaultRoot
        {
            get
            {
                var profile = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!String.IsNullOrEmpty(TestId))
                {
                    Guid id;
                    if (!Guid.TryParseExact(TestId, "N", out id)) throw new InvalidOperationException("隔离目录标识无效");
                    profile = Path.Combine(Path.GetTempPath(), "NoteRope-Test-" + id.ToString("N"));
                }
                return Path.Combine(profile, "NoteRope", "data");
            }
        }
        public readonly string Root;
        public StickyNoteState State { get; private set; }
        readonly string file;
        readonly JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        public StickyNoteStore(string root)
        {
            Root = Path.GetFullPath(root); file = Path.Combine(Root, "notes.json"); State = new StickyNoteState();
            if (!File.Exists(file)) return;
            try
            {
                var json = File.ReadAllText(file, new UTF8Encoding(false, true));
                var data = serializer.DeserializeObject(json) as IDictionary<string, object>;
                if (data == null || !data.ContainsKey("Notes")) throw new InvalidDataException("缺少便签列表。");
                var loaded = serializer.ConvertToType<StickyNoteState>(data);
                if (loaded == null) throw new InvalidDataException("便签数据为空。");
                if (loaded.Notes == null || loaded.Notes.Any(n => n == null || String.IsNullOrWhiteSpace(n.Id) || !Enum.IsDefined(typeof(NotePlacement), n.Placement))
                    || loaded.Notes.Select(n => n.Id).Distinct().Count() != loaded.Notes.Count)
                    throw new InvalidDataException("便签记录不完整或 ID 重复。");
                if (string.IsNullOrWhiteSpace(loaded.Theme)) loaded.Theme = "linen";
                if (loaded.DisplayDevice == null) loaded.DisplayDevice = "";
                if (!StickyNoteRules.IsValidShortcut(loaded.ToggleModifiers, loaded.ToggleKey)) { loaded.ToggleModifiers = 3; loaded.ToggleKey = (uint)'T'; }
                loaded.Notes = loaded.Notes.Where(note => note != null && !string.IsNullOrWhiteSpace(note.Id))
                    .Select(note => { if (note.Content == null) note.Content = ""; if (note.ColorIndex < 0 || note.ColorIndex > 4) note.ColorIndex = 0; return note; }).ToList();
                State = loaded;
            }
            catch (Exception error)
            {
                throw new InvalidDataException("便签数据无法读取，原文件已保留：" + file, error);
            }
        }

        public void Save()
        {
            string temporary = file + ".tmp";
            try
            {
                Directory.CreateDirectory(Root);
                File.WriteAllText(temporary, serializer.Serialize(State), new UTF8Encoding(false));
                StickyNoteRules.Commit(temporary, file);
            }
            catch (Exception error)
            {
                try { Log(error); } catch { }
                throw;
            }
        }

        public void Log(Exception error)
        {
            Directory.CreateDirectory(Root);
            File.AppendAllText(Path.Combine(Root, "error.log"), DateTime.Now.ToString("s") + " " + error + Environment.NewLine);
        }
    }

    internal static class StickyNoteRules
    {
        public static bool IsValidShortcut(uint modifiers, uint key)
        {
            return modifiers != 0 && (modifiers & ~15u) == 0 && key >= 0x20 && key <= 0xFE && key != 0x5B && key != 0x5C && (key < 0xA0 || key > 0xA5);
        }
        public static void Commit(string temporary, string destination)
        {
            if (File.Exists(destination)) File.Replace(temporary, destination, null);
            else File.Move(temporary, destination);
        }
    }
}
