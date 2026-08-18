# CineCam Shot Playback Runtime Validation

This checklist is for manual runtime validation after build-only checkpoints pass. Do not run these steps automatically unless runtime smoke testing has been explicitly requested.

## Prerequisites

- Build `CineCam.csproj` for the target runtime.
- Copy the built DLL into the local Schedule I `Mods` folder only when runtime validation is approved.
- Use the game's native save loading path and validate inside the `Main` scene.

## Main Scene Editor Checks

- Load a native save into `Main`.
- Press `F1` and verify the CineCam editor appears.
- Verify the bottom timeline band is visible with play, pause, stop, frame-step, loop, and scrub controls.
- Press `F1` again and verify all editor UI disappears, including the timeline band.
- Confirm the game view is clean for capture when the editor is hidden.

## Timeline Playback Checks

- Enter free-cam mode.
- Open `Shots`.
- Save at least two shots.
- Use `Add` on saved shots and verify they are accepted into the active timeline.
- Use `Capture Keyframe` and verify no visible exception or log error is produced.
- Use timeline play, pause, stop, frame-step, and scrub controls.
- Verify camera movement follows the generated timeline and does not require F-key playback shortcuts.
- Press `Escape` during playback and verify playback or camera state exits cleanly.

## Entity Binding Checks

- Use `Attach Player` on a timeline keyframe or dolly point.
- Play or scrub the timeline while the local player exists.
- Verify the camera follows the local-player-relative transform.
- Enter a known scene object path in `Target path...`, use `Attach Target`, then play or scrub the timeline.
- Temporarily use an unresolved target path and verify attach fails cleanly without throwing.

## Multi-Display Checks

- On a single-display machine, verify the timeline status reports `Single display` or `Display unavailable`.
- On a multi-display machine, use the timeline `Camera` role dropdown and `Output` dropdown to assign a preview or aux camera rig to display index `1`.
- Verify Unity activates the secondary display once and the status reports `Display 2 active`.
- Verify single-display behavior still works after multi-display controls are unused.

## Out Of Scope For V1

- Animation action authoring and playback UX is intentionally not part of the v1 validation pass.
- Existing adapter/model code can remain as a foundation, but v1 should not expose animation controls in the editor UI.

## Log Checks

- Inspect `Latest.log` after validation.
- Confirm CineCam loaded once.
- Confirm there are no CineCam exceptions from timeline UI creation, playback update, entity resolution, or multi-display status.
