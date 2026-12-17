using System;
using System.IO;
using System.Linq;

namespace ScreenLine.Tests
{
    internal static class StickyNoteTests
    {
        static int assertions;
        static void Check(bool value, string name) { assertions++; if (!value) throw new Exception("失败：" + name); Console.WriteLine("通过：" + name); }
        public static int Main()
        {
            string root = Path.Combine(Path.GetTempPath(), "NoteRope-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new StickyNoteStore(root); var notes = new StickyNoteCollection(store);
                Check(notes.Items.Count == 0, "新数据目录为空");
                var first = notes.Create("重复内容"); var second = notes.Create("重复内容"); var draft = notes.Create("");
                Check(first.Id != second.Id && notes.Items.Count == 3, "重复正文使用独立 ID");
                Check(draft.Content == "" && draft.Id.Length == 32, "空白草稿可创建");
                Check(notes.CreateFromPaste(" \r\n\t") == null, "空白粘贴不会创建便签");
                notes.UpdateContent(first, "改过的文字\n第二行");
                var loaded = new StickyNoteCollection(new StickyNoteStore(root));
                Check(loaded.Items.Count == 3 && loaded.Items.Single(n => n.Id == first.Id).Content == "改过的文字\n第二行", "JSON 重载保留编辑内容");
                Check(StickyNoteStore.DefaultRoot == Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NoteRope", "data"), "便签数据目录与 PicRope 隔离");

                var longText = "中英文\n" + new string('文',50000) + "🌿";
                var pasted = notes.CreateFromPaste(longText);
                Check(pasted.Placement == NotePlacement.Rope && pasted.Preview.Length <= 161 && pasted.Preview.EndsWith("…") &&
                    new StickyNoteStore(root).State.Notes.First().Content == longText, "粘贴长文完整保存且预览限长");
                notes.SetPlacement(first, NotePlacement.Desktop);
                notes.SetPlacement(second, NotePlacement.Box);
                var restored = new StickyNoteStore(root).State.Notes;
                Check(restored.Single(n=>n.Id==first.Id).Placement == NotePlacement.Desktop && restored.Single(n=>n.Id==second.Id).Placement==NotePlacement.Box,
                    "重启保留桌面和待挂状态");
                using (var locked = new FileStream(Path.Combine(root,"notes.json"),FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    bool blocked=false;
                    try { notes.SetPlacements(new[] { first,second }, NotePlacement.Rope); }
                    catch (IOException) { blocked=true; }
                    Check(blocked && first.Placement==NotePlacement.Desktop && second.Placement==NotePlacement.Box &&
                        new StickyNoteStore(root).State.Notes.Count(n=>n.Placement!=NotePlacement.Rope)==2,
                        "批量挂回写入失败，桌面与待挂状态全部回退");
                }
                notes.DeleteMany(new[] { pasted, draft });
                Check(new StickyNoteStore(root).State.Notes.Count == 2, "批量删除只移除所选便签");
                int changes=0;
                notes.Changed+=delegate { changes++; };
                string backup = root + ".backup"; Directory.Move(root, backup); File.WriteAllText(root, "blocks a directory");
                bool editFailed = false; try { notes.UpdateContent(first, "未能落盘但保留"); } catch { editFailed = true; }
                Check(editFailed && first.Content == "未能落盘但保留", "保存失败时保留最新编辑文本");
                bool deleteFailed = false; try { notes.Delete(second); } catch { deleteFailed = true; }
                Check(deleteFailed && notes.Items.Any(n => n.Id == second.Id), "删除失败时恢复便签集合");
                bool createFailed = false; try { notes.Create("不能保存"); } catch { createFailed = true; }
                Check(createFailed && notes.Items.Count == 2, "新建失败时撤回未保存项目");
                bool moveFailed=false; try { notes.SetPlacement(first,NotePlacement.Rope); } catch (IOException) { moveFailed=true; }
                Check(moveFailed && first.Placement==NotePlacement.Desktop && changes==0,"失败操作不通知成功，挂回失败恢复原状态");
                File.Delete(root); Directory.Move(backup,root);
                notes.Save();
                Check(new StickyNoteStore(root).State.Notes.Single(n=>n.Id==first.Id).Content=="未能落盘但保留" && changes==1,"恢复可写后重新保存最新内容");
                var file=Path.Combine(root,"notes.json");
                File.WriteAllText(file,"{\"Notes\":[{\"Id\":\"old\",\"Content\":\"旧便签\"}]}");
                Check(new StickyNoteStore(root).State.Notes.Single().Placement==NotePlacement.Rope,"旧版缺少可选字段时使用默认值");
                foreach (var invalid in new[] { "损坏", "{}", "{\"Notes\":null}", "{\"Notes\":[{\"Id\":\"a\"},{\"Id\":\"a\"}]}", "{\"Notes\":[{\"Id\":\"a\",\"Placement\":8}]}" })
                {
                    File.WriteAllText(file,invalid);
                    bool rejected=false; try { new StickyNoteStore(root); } catch(InvalidDataException) { rejected=true; }
                    Check(rejected && File.ReadAllText(file)==invalid,"拒绝无效数据并原样保留文件");
                }
                Console.WriteLine("通过：" + assertions + " 项断言"); return 0;
            }
            finally { try { if (Directory.Exists(root)) Directory.Delete(root, true); if (File.Exists(root)) File.Delete(root); if (Directory.Exists(root + ".backup")) Directory.Delete(root + ".backup", true); } catch { } }
        }
    }
}
