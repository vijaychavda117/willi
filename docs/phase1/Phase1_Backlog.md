# Phase 1 Backlog

> Work items are ordered by priority.  
> Each item must end with a clean build and passing tests.

## BL-000 — Make Build Green

- Fix all compile errors.
- Fix event handler signatures:
  - `EventHandler<TEventArgs>` pattern.
  - `(object sender, TEventArgs e)` signature.
- Fix missing event args properties:
  - `ClipAddedToTrackEventArgs`
  - `ClipRemovedFromTrackEventArgs`
  - `MediaAddedEventArgs`
  - `MediaRemovedEventArgs`
  - `ProjectOpenedEventArgs`
  - `CurrentPositionChangedEventArgs`
- Fix nullability warnings that cause noise.
- Reduce warnings where practical.
- Run all existing tests.

**Done when:** `dotnet build` has 0 errors and tests pass.

---

## BL-001 — Implement ProjectService

- Add `CreateProject()`.
- Add `OpenProject()`.
- Add `SaveProject()`.
- Add `SaveProjectAs()`.
- Add `GetRecentProjects()`.
- Add `AddMediaToProject()`.
- Add `RemoveMediaFromProject()`.
- Serialize/deserialize:
  - Media library.
  - Tracks.
  - Clips.
  - Timeline position.

**Done when:** Save/load round-trip works in tests.

---

## BL-002 — Implement MediaService

- Add `GetMediaFiles()`.
- Add `AddMediaFile()`.
- Add `RemoveMediaFile()`.
- Validate supported media extensions.
- Generate thumbnails using FFmpeg or a placeholder.
- Extract duration and resolution.
- Raise `MediaAdded` / `MediaRemoved` events.

**Done when:** Imported media appears in library and project.

---

## BL-003 — Implement TimelineService

- Add `AddTrack()`.
- Add `RemoveTrack()`.
- Add `AddClipToTrack()`.
- Add `RemoveClipFromTrack()`.
- Add `MoveClipToTrack()`.
- Raise timeline update events.
- Maintain current position.
- Play, pause, stop methods.

**Done when:** Timeline service can be tested without UI.

---

## BL-004 — Implement Playback Engine

- Connect playback timer tick.
- Advance playhead based on project FPS.
- Fire `CurrentPositionChanged` events.
- Update playhead in timeline UI.
- Render placeholder frames in preview.

**Done when:** Spacebar playback advances playhead.

---

## BL-005 — Media Library UI Integration

- Wire "Add Media" toolbar/menu to `MediaService`.
- Display media files in `MediaListView`.
- Add drag/drop support from library to timeline.
- Add file dialog support.
- Show thumbnails and metadata.

**Done when:** User can import media and see it.

---

## BL-006 — Core Editing Commands

- Implement `TrimStartCommand`.
- Implement `TrimEndCommand`.
- Implement `SplitClipCommand`.
- Implement `RippleDeleteCommand`.
- Implement `RollEditCommand`.
- Wire commands to `ICommandInvoker`.
- Implement undo/redo.

**Done when:** Commands modify timeline and can be undone.

---

## BL-007 — Keyboard Shortcuts and Menu Actions

- Space = Play/Pause.
- Ctrl+B = Split at playhead.
- Ctrl+Z = Undo.
- Ctrl+Y / Ctrl+Shift+Z = Redo.
- T = Trim start? (optional)
- R = Roll? (optional)

**Done when:** Shortcuts match menu/toolbar actions.

---

## BL-008 — End-to-End Save/Load Tests

- Create project.
- Import media.
- Add track.
- Add clip.
- Split clip.
- Trim clip.
- Save project.
- Reopen project.
- Assert timeline state matches.

**Done when:** Automated integration test passes.

---

## BL-009 — Manual Smoke Test

Create a test checklist:

1. Launch app.
2. New project.
3. Import 3 media files.
4. Add video/audio to timeline.
5. Play / Pause / Stop.
6. Split at playhead.
7. Trim clip.
8. Ripple delete.
9. Undo all actions.
10. Save project.
11. Open project.
12. Confirm timeline looks the same.

**Done when:** A human can follow the checklist successfully.
```