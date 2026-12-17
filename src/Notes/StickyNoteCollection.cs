using System;
using System.Collections.Generic;
using System.Linq;

namespace ScreenLine
{
    internal sealed class StickyNoteCollection
    {
        public readonly StickyNoteStore Store;
        public List<StickyNote> Items { get { return Store.State.Notes; } }
        public event Action Changed;
        public StickyNoteCollection(StickyNoteStore store) { Store = store; }

        public StickyNote Create(string content)
        {
            var note = new StickyNote { Id = Guid.NewGuid().ToString("N"), Content = content ?? "", CreatedUtc = DateTime.UtcNow, ModifiedUtc = DateTime.UtcNow, ColorIndex = Items.Count % 5, Placement = NotePlacement.Rope };
            Items.Insert(0, note);
            try { Store.Save(); } catch { Items.Remove(note); throw; }
            RaiseChanged(); return note;
        }

        public StickyNote CreateFromPaste(string text) { return string.IsNullOrWhiteSpace(text) ? null : Create(text); }

        public void UpdateContent(StickyNote note, string content)
        {
            if (note == null || !Items.Contains(note)) throw new InvalidOperationException("便签已不存在。");
            note.Content = content ?? ""; note.ModifiedUtc = DateTime.UtcNow;
            Store.Save();
            RaiseChanged();
        }

        public void SetPlacement(StickyNote note, NotePlacement placement)
        {
            SetPlacements(new[] { note }, placement);
        }

        public void SetPlacements(IEnumerable<StickyNote> selected, NotePlacement placement)
        {
            var targets = new HashSet<StickyNote>(selected);
            var previous = Items.Where(n=>targets.Contains(n) && n.Placement!=placement).ToDictionary(n=>n,n=>n.Placement);
            if (previous.Count==0) return;
            foreach (var n in previous.Keys) n.Placement=placement;
            try { Store.Save(); }
            catch
            {
                foreach (var old in previous) old.Key.Placement=old.Value;
                throw;
            }
            RaiseChanged();
        }

        public void Delete(StickyNote note) { DeleteMany(new[] { note }); }

        public void DeleteMany(IEnumerable<StickyNote> selected)
        {
            var ids = new HashSet<string>(selected.Where(note => note != null).Select(note => note.Id));
            var previous = Items.ToArray();
            if (Items.RemoveAll(note => ids.Contains(note.Id)) == 0) return;
            try { Store.Save(); } catch { Items.Clear(); Items.AddRange(previous); throw; }
            RaiseChanged();
        }

        public void Save() { Store.Save(); RaiseChanged(); }
        void RaiseChanged()
        {
            var changed = Changed;
            if (changed == null) return;
            foreach (Action callback in changed.GetInvocationList())
            {
                try { callback(); }
                catch (Exception error) { try { Store.Log(error); } catch { } }
            }
        }
    }
}
