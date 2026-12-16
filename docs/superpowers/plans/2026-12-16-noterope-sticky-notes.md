# NoteRope Sticky Notes Implementation Plan

> **For agentic workers:** Implement the tasks in order in this isolated checkout. Each task is a review checkpoint; run its listed validation before continuing.

**Goal:** Turn PicRope into an independent NoteRope Windows desktop app where editable sticky notes replace images on the rope, in the collection window, and as pinned desktop cards.

**Architecture:** Keep the existing rope, clothespins, reveal animation, appearance, tray, and monitor infrastructure. Add a separate JSON note store and note model; replace image cards and pin windows with native WPF note views; use an independent executable, install path, and data directory so existing PicRope installations and notes are unaffected.

**Tech Stack:** C# 7-era syntax, WPF, .NET Framework 4.8, PowerShell build/package scripts, `JavaScriptSerializer`, Windows clipboard APIs.

---

## File map

- `src/StickyNotes.cs` — note model, isolated JSON persistence, create/edit/mark/delete operations, paste validation and debounced-save support primitives.
- `src/NoteCard.cs` — paper preview, clothespin, click-to-copy, double-click edit, and right-click note actions.
- `src/PinnedNoteWindow.cs` — topmost desktop note with native multiline editing, dragging, and return-to-rope behavior.
- `src/StickyNoteWindow.cs` — non-modal editing window for notes opened from the rope or collection.
- `src/NoteBoxWindow.cs` — searchable collection, selection, rehang, delete, and create/paste actions adapted from `TextWindow`.
- `src/ShelfWindow.cs` — retain rope/reveal/monitor motion; replace `Gallery`/`ShotCard` content with `StickyNoteCollection`/`NoteCard` and expose create, paste, and note-box actions.
- `src/App.cs`, `src/TrayPanel.cs` — replace screenshot and clipboard-history startup/actions with note lifecycle and tray entries; retain appearance, display, and visibility controls.
- `src/WindowsClipboard.cs` — add user-triggered plain-text read/write helpers with bounded retries and no background listener for note content.
- `src/App.config`, `build.ps1`, `package.ps1`, `packaging/Install.cmd`, `packaging/install.ps1`, `packaging/uninstall.ps1` — build/install an independent `NoteRope.exe`; use `%LocalAppData%/Programs/NoteRope` and `%LocalAppData%/NoteRope/data`; remove WebView/editor payload and PicRope update hooks from the shipped app.
- `src/App.cs`, `src/assets/` — set NoteRope assembly/product identity and create a distinct sticky-note icon.
- `README.md` — replace screenshot product instructions with NoteRope use/build/license instructions. Keep `LICENSE` and upstream clauses in `NOTICE`.
- `tests/StickyNoteTests.cs`, `tests/StickyNoteWindowTests.cs`, `build.ps1` — add targeted persistence and UI automation coverage to existing build switches without altering user data.

## Task 1: Add isolated sticky-note persistence

**Files:**
- Create: `src/StickyNotes.cs`
- Create: `tests/StickyNoteTests.cs`
- Modify: `build.ps1`

- [ ] Define `StickyNote` with immutable ID/creation time and mutable content, color index, hanging status, and modified time. Persist a list to a `StickyNoteStore` rooted at `%LocalAppData%/NoteRope/data/notes.json`; use temp-file plus `File.Replace`/`File.Move` atomic writes. Never derive IDs from content, and allow duplicate and empty drafts.
- [ ] Expose collection operations `Create`, `UpdateContent`, `SetHanging`, `Delete`, and `DeleteMany`. On create/mark/delete persistence failure, restore the pre-operation collection. For edits, retain the latest in-memory text and report save failure so the editor can retry without clearing the user's draft. Raise `Changed` only after successful durable operations.
- [ ] Add `ReadClipboardText` validation at the app boundary: null/whitespace produces no note; clipboard access failure returns an error without modifying the store. Keep this explicit-call only.
- [ ] Add tests for JSON round-trip and old/missing note files, unique IDs with duplicate content, empty drafts, whitespace paste rejection, edit persistence, delete rollback on unwritable paths, and isolated note data paths.
- [ ] Add a `StickyNoteTests` build switch compiling `src/StickyNotes.cs` plus `tests/StickyNoteTests.cs`; run `.build.ps1 -StickyNoteTests` and expect every named case to pass.

## Task 2: Implement editable rope and desktop notes

**Files:**
- Create: `src/NoteCard.cs`
- Create: `src/StickyNoteWindow.cs`
- Create: `src/PinnedNoteWindow.cs`
- Modify: `src/ShelfWindow.cs`
- Modify: `src/WindowsClipboard.cs`
- Test: `tests/StickyNoteWindowTests.cs`

- [ ] Replace the shelf's image-card collection with note cards driven by `StickyNoteCollection`; keep rope spring, reveal/hide, card spacing, scrolling, themes, clothespin swing, and display positioning.
- [ ] Render each card as a fixed-size colored paper with a clamped multiline text preview; clicking writes its full content to the clipboard, double-clicking opens one editor for its ID, the grip opens one pinned window, and right-click offers edit/copy/pin/rehang/delete.
- [ ] Implement `StickyNoteWindow` with a multiline `TextBox` and a 350 ms dispatcher debounce. Keep the latest text visible after a write failure, show a retryable save-status message, flush on close, and prevent global hotkeys from stealing normal editor keystrokes.
- [ ] Implement `PinnedNoteWindow` with a native multiline text editor, topmost borderless paper, drag-to-move, an accessible pin button, and rehang event. Persist edits through the same debounced collection method; prevent a second active pin window for one note ID.
- [ ] Add UI automation cases for Chinese IME-friendly multiline input, clip preview truncation, click-to-copy text, double-click editor, direct pinned editing, pin return, and duplicate-window prevention. Run `.build.ps1 -StickyNoteWindowTests` on Windows and expect all UI cases to pass.

## Task 3: Replace text history and basket with the note box

**Files:**
- Create: `src/NoteBoxWindow.cs`
- Modify: `src/ShelfWindow.cs`
- Modify: `src/App.cs`
- Modify: `src/TrayPanel.cs`
- Test: `tests/StickyNoteWindowTests.cs`

- [ ] Adapt the search/list/selection/confirm-delete patterns in `TextWindow` to `NoteBoxWindow`, binding rows to `StickyNote`. Add “新建便签” and “粘贴成便签”, all/unglued filters, text search, copy, edit, batch rehang, and count-aware delete confirmation.
- [ ] Route shelf and tray collection actions to the same single `NoteBoxWindow`. Add shelf create and paste buttons; paste creates a hanging note and opens its editor. Empty clipboard gives a short tray notice and creates nothing.
- [ ] Replace `ShotAction` dispatch with note actions. Remove startup construction and listeners for `CapturePipeline`, `Gallery`, screenshot folder monitoring, auto clipboard image/text collection, region capture, `TextCollection`, basket, and WebView image editor from the shipped application flow.
- [ ] Preserve tray visibility toggle, appearance selection, display selection, launch-at-login, and show/hide hotkey. Change the global capture shortcut to the new-note action or remove its registration and label consistently; keep conflict handling for the visibility shortcut.
- [ ] Verify with `.build.ps1 -BuildOnly` and the focused note-box UI tests; inspect the tray menu to confirm no screenshot or clipboard-history options remain.

## Task 4: Give NoteRope independent identity, install, and data paths

**Files:**
- Modify: `src/App.cs`, `src/App.config`, `src/assets/PicRope.ico`
- Modify: `build.ps1`, `package.ps1`, `packaging/Install.cmd`, `packaging/install.ps1`, `packaging/uninstall.ps1`
- Modify: `src/TrayPanel.cs`, `src/AppUpdates.cs` or its build inclusion
- Modify: `README.md`
- Preserve: `LICENSE`, `NOTICE`, upstream attribution text

- [ ] Change executable, assembly title, product name, tray name, shortcut name, uninstall registry key, and install directory to NoteRope; use a distinct sticky-note icon. Keep `LICENSE` and `NOTICE` packaged.
- [ ] Make installation target `%LocalAppData%/Programs/NoteRope`; make notes target `%LocalAppData%/NoteRope/data`; do not read, rename, delete, or migrate the PicRope install or its `data` folder. Uninstall removes only NoteRope's program files and leaves the note data folder intact.
- [ ] Remove PicRope GitHub update checks, release download/replace logic, Quark download references, WebView2 editor files, and image-only runtime assets from the NoteRope package so it cannot self-replace with upstream PicRope.
- [ ] Rewrite README for manual/clipboard-paste note creation, editing, pinning, persistence, installation, build commands, and retained upstream license/name/icon obligations.
- [ ] Build and package; inspect archive entries and script literals to ensure the artifact installs `NoteRope.exe` only into NoteRope paths and contains no PicRope executable/update payload.

## Task 5: Final validation and review

**Files:** all implementation files above

- [ ] Run `.build.ps1 -StickyNoteTests -BuildOnly` and verify `NoteRope.exe` compiles plus persistence cases pass.
- [ ] Run `.build.ps1 -StickyNoteWindowTests` on Windows; verify note-box search, multi-select, IME/multiline editing, pinning, close/rehang, and save retry.
- [ ] Run `.build.ps1 -Package`; inspect the ZIP's manifest and SHA256 output and install into a fresh temporary Windows profile/path, confirming existing PicRope files are untouched.
- [ ] Review migration/privacy/error cases against `docs/superpowers/specs/2026-12-16-sticky-notes-design.md`; inspect `git diff --check`, remove accidental generated artifacts, and report any Windows display/IME behavior that could not be exercised in this workspace.
