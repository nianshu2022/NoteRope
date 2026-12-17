using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace ScreenLine
{
    internal enum NotePlacement { Rope, Box, Desktop }

    internal sealed class StickyNote
    {
        public string Id { get; set; }
        public string Content { get; set; }
        public DateTime CreatedUtc { get; set; }
        public DateTime ModifiedUtc { get; set; }
        [ScriptIgnore]
        public DateTime ModifiedLocal { get { return ModifiedUtc.ToLocalTime(); } }
        public int ColorIndex { get; set; }
        public NotePlacement Placement { get; set; }

        [ScriptIgnore]
        public string Preview { get { return String.IsNullOrEmpty(Content) ? "空白便签" : Content.Length > 160 ? Content.Substring(0, Char.IsHighSurrogate(Content[159]) ? 159 : 160) + "…" : Content; } }
        [ScriptIgnore]
        public string PaperColor { get { return NotePaper.Colors[ColorIndex]; } }
        [ScriptIgnore]
        public string Location { get { return Placement == NotePlacement.Rope ? "绳上" : Placement == NotePlacement.Box ? "待挂" : "桌面"; } }
        public StickyNote() { Content = ""; }
    }

    internal sealed class StickyNoteState
    {
        public List<StickyNote> Notes { get; set; }
        public string Theme { get; set; }
        public string DisplayDevice { get; set; }
        public bool RevealOnTopHover { get; set; }
        public uint ToggleModifiers { get; set; }
        public uint ToggleKey { get; set; }

        public StickyNoteState()
        {
            Notes = new List<StickyNote>(); Theme = "linen"; DisplayDevice = ""; RevealOnTopHover = true;
            ToggleModifiers = 3; ToggleKey = (uint)'T';
        }
    }
}
