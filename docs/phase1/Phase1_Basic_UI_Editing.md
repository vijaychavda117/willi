# Phase 1: Basic UI & Editing

## Project
Willi AI Editor Pro

## Objective
Build a stable, usable foundation for a professional AI-powered video editor with:

- A timeline UI showing tracks and clips.
- Basic editing tools: trim, split, ripple, roll.
- Media import and library management.
- Basic playback controls.

## Constraints
- Must run on Windows with .NET 8 and WinForms.
- Must use the existing Clean Architecture, DI, EventBus, and Command patterns.
- Must remain usable with free/open-source dependencies.
- Paid AI APIs are optional, not required for Phase 1.
- No AI-powered editing features in Phase 1.

## In Scope

### 1. UI Layout
- Main window with:
  - Menu bar: File, Edit, View, AI, Help.
  - Toolbar with file, edit, and playback actions.
  - Left panel: Media Library and Effects.
  - Center panel: Preview and Timeline.
  - Right panel: Properties and Mixer.
  - Status bar with time and playback state.

### 2. Timeline UI
- Draw time ruler with time labels.
- Draw playhead line.
- Draw track lanes:
  - Video tracks.
  - Audio tracks.
- Render clip blocks with basic visual representation.
- Support hit testing for future drag-and-drop and selection.

### 3. Media Import & Library Management
- Add media via toolbar/menu.
- Add media via drag-and-drop into the Media Library.
- Show media list with:
  - Thumbnail.
  - Filename.
  - Duration.
  - Resolution/sample rate if available.
- Remove media from library.
- Keep media associated with the project.

### 4. Basic Playback
- Play / Pause / Stop controls.
- Space toggles Play/Pause.
- Time display in `HH:MM:SS.mmm`.
- Playhead advances during playback.
- Timeline scrubbing by clicking/dragging on ruler.
- Preview window renders a placeholder frame until real rendering is available.

### 5. Basic Editing Tools
- Trim start: set clip start to playhead.
- Trim end: set clip end to playhead.
- Split: split a clip at the playhead into two clips.
- Ripple delete: delete clip and close the gap.
- Roll edit: adjust the boundary between two adjacent clips without changing total duration.
- Undo/redo support for all editing operations.

### 6. Project Persistence
- Create new project.
- Open project.
- Save project.
- Save project as.
- Save and restore:
  - Media library entries.
  - Tracks.
  - Clips.
  - Playhead position.
  - Timeline state.

## User Stories
- As a user, I can create a project and import footage.
- As a user, I can see imported media in the library.
- As a user, I can drag media to the timeline and create clips.
- As a user, I can move the playhead, play, pause, and stop.
- As a user, I can trim and split clips.
- As a user, I can undo/redo my edits.
- As a user, I can save the project and reopen it later.

## Acceptance Criteria
- `dotnet build` succeeds with 0 errors.
- `dotnet test` passes.
- App launches without unhandled exceptions.
- Media import works from file dialog and drag-and-drop.
- Timeline displays clips correctly.
- Playback moves the playhead.
- Trim, split, ripple, and roll commands modify the timeline and can be undone.
- Save/load preserves the timeline and media library.

## Non-Goals / Out of Scope
- No video export/render pipeline.
- No effects or transitions.
- No color grading.
- No AI analysis.
- No multi-camera editing.
- No collaboration features.
```