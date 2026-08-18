# CineCam Shot Playback Foundation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build CineCam's shot playback into a real replay-editor foundation with timeline playback, smooth UI controls, entity-attached cameras, multi-camera/multi-display support, and an animation-control path.

**Architecture:** Split the feature into a pure timeline domain model, a playback/evaluation engine, and Unity-facing adapters. Keep `CinematicCameraManager` as a coordinator, keep `Core.cs` lifecycle-focused, and expose editor controls through the existing F1-hidden `EditorUI` so capture stays clean when the UI is hidden.

**Tech Stack:** C#, Unity UI, MelonLoader, Harmony, Schedule One Mono/IL2CPP aliases, Newtonsoft.Json, Unity `Camera.targetDisplay`, Unity `Display.Activate()`, Unity `Animator`/`Animation` adapters.

---

## Current State

- `CineCam\Services\CameraShotPlaybackController.cs` stores an ordered list of saved shots and plays them with a coroutine, hardcoded `SmoothStep`, `3.0f` transitions, and `1.0f` holds.
- `CineCam\Models\CameraShot.cs` stores name, position, rotation, FOV, and optional screenshot path.
- `CineCam\Models\CameraSequence.cs` stores shot names and default durations, but it is not a timeline or track model.
- `CineCam\UI\Panels\ShotPanel.cs` is a shot asset list with save/load/delete buttons.
- `CineCam\UI\EditorUI.cs` owns the F1-hidden editor canvas and top toolbar. New replay editor UI should attach here, not as a separate always-visible canvas.
- `CineCam\CineCam.csproj` already references `Unity.Timeline`, `UnityEngine.AnimationModule`, and Unity camera/display assemblies, but the first implementation should use CineCam-owned serializable models. Unity Timeline can be explored later once runtime compatibility is proven.

## External API Notes

- Unity multi-display requires explicit activation of additional displays at runtime; once activated, a display cannot be deactivated during that session. Unity supports assigning cameras to displays through `Camera.targetDisplay`, with a documented maximum of 8 displays. Official references: [Unity Multi-display manual](https://docs.unity3d.com/6000.4/Documentation/Manual/MultiDisplay.html), [Camera.targetDisplay](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/Camera-targetDisplay.html).
- Unity animation control should start behind an adapter because Schedule One may use a mix of `Animator`, legacy `Animation`, and game-specific avatar controllers. Official references: [Animator.CrossFade](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/Animator.CrossFade.html), [Animation.CrossFade](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/Animation.CrossFade.html).

## Non-Goals For The Foundation Pass

- Do not build a full spline editor before the timeline/playback model can represent keyframes, tracks, clips, scrubbing, and interpolation cleanly.
- Do not replace Schedule One animation state machines globally. Phase 6 only adds discoverable, opt-in animation actions through adapters.
- Do not make the replay timeline visible when the editor is hidden. F1 remains the capture-safe hide/show boundary.
- Do not rely on runtime-only local mirrors of Schedule One source. Use generated assemblies, reflection adapters, or public runtime types.

## File Structure

### Domain Models

- Create `CineCam\Models\Playback\CineTimelineDocument.cs`
  Owns document identity, schema version, duration, tracks, markers, and metadata.
- Create `CineCam\Models\Playback\TimelineTrack.cs`
  Owns typed track metadata: camera, entity, animation, marker, and future audio/event tracks.
- Create `CineCam\Models\Playback\TimelineClip.cs`
  Owns time range, clip type, easing, source references, and clip-local keyframes.
- Create `CineCam\Models\Playback\CameraKeyframe.cs`
  Owns camera transform/FOV/focus properties at a timeline time.
- Create `CineCam\Models\Playback\EntityBinding.cs`
  Owns stable target references for player, NPCs, vehicles, scene objects, and manual transforms.
- Create `CineCam\Models\Playback\PlaybackEnums.cs`
  Owns `TimelineTrackType`, `PlaybackState`, `InterpolationMode`, `EntityBindingKind`, and `CameraOutputRole`.

### Playback Services

- Create `CineCam\Services\Playback\TimelineRepository.cs`
  Saves/loads timeline documents under `MelonEnvironment.UserDataDirectory\CineCam\Timelines`.
- Create `CineCam\Services\Playback\PlaybackClock.cs`
  Owns play/pause/stop/scrub/loop/time-scale-independent ticking.
- Create `CineCam\Services\Playback\CameraTimelineEvaluator.cs`
  Evaluates timeline time into camera transform/FOV/future camera settings.
- Create `CineCam\Services\Playback\TimelinePlaybackController.cs`
  Coordinates documents, state, clock, camera evaluator, and public commands for UI and hotkey compatibility.
- Modify `CineCam\Services\CameraShotPlaybackController.cs`
  Turn it into a compatibility facade that delegates new playback work to `TimelinePlaybackController`.
- Modify `CineCam\Managers\CinematicCameraManager.cs`
  Keep only high-level commands: save keyframe, load timeline, play/pause/scrub/stop, select output camera.

### Editor UI

- Create `CineCam\UI\Timeline\TimelinePanel.cs`
  Bottom-docked replay-editor timeline with playhead, tracks, clips, and selection.
- Create `CineCam\UI\Timeline\TransportBar.cs`
  Play, pause, stop, step, loop, speed, current time, and duration controls.
- Create `CineCam\UI\Timeline\TimelineClipView.cs`
  Reusable visual component for clips/keyframes.
- Modify `CineCam\UI\EditorUI.cs`
  Add bottom timeline region under the existing F1-controlled canvas.
- Modify `CineCam\UI\Panels\ShotPanel.cs`
  Reframe saved shots as assets/keyframes that can be added to the active timeline.
- Modify `CineCam\UI\Panels\HelpPanel.cs`
  Reduce hotkey emphasis and document F1 as the editor visibility control plus optional power-user shortcuts.

### Entity, Camera Rig, Multi-Display, Animation

- Create `CineCam\Services\Entities\CineEntityRegistry.cs`
  Registers and resolves entity targets without coupling playback to Schedule One classes.
- Create `CineCam\Services\Entities\IEntityResolver.cs`
  Contract for resolving `EntityBinding` to a live `Transform`.
- Create `CineCam\Services\Entities\PlayerEntityResolver.cs`
  Resolves the local player and known player camera anchors.
- Create `CineCam\Services\Entities\SceneObjectEntityResolver.cs`
  Resolves explicitly captured scene object paths when stable enough.
- Create `CineCam\Services\Cameras\CineCameraRig.cs`
  Owns a Unity `Camera`, target role, display index, active state, and transform source.
- Create `CineCam\Services\Cameras\CameraRigManager.cs`
  Creates, names, enables, disables, and selects CineCam-managed cameras.
- Create `CineCam\Services\Cameras\MultiDisplayController.cs`
  Activates available displays once, assigns cameras to display indices, and reports fallback status when only one display exists.
- Create `CineCam\Services\Animation\AnimationControlService.cs`
  Adapter over `Animator` and legacy `Animation` components.
- Create `CineCam\Services\Animation\AnimationTargetRegistry.cs`
  Discovers animation-capable targets from selected entities.

### Tests And Validation

- Create `CineCam.Tests\CineCam.Tests.csproj` for pure model/playback tests that do not require Unity runtime objects.
- Create `CineCam.Tests\Playback\TimelineRepositoryTests.cs`.
- Create `CineCam.Tests\Playback\PlaybackClockTests.cs`.
- Create `CineCam.Tests\Playback\CameraTimelineEvaluatorTests.cs`.
- Keep mod build validation as `dotnet build .\CineCam.csproj -c Il2cpp -p:AutomateLocalDeployment=false -v:q -clp:ErrorsOnly`.
- When runtime validation is requested, use the native game save/load path and verify in `Main`, but do not include runtime smoke tests in foundation build-only checkpoints unless explicitly requested.

---

## Phase 1: Timeline Domain And Persistence Foundation

**Objective:** Replace the concept-only `CameraSequence` shape with a timeline document model that can support tracks, clips, keyframes, future splines, entity bindings, and animation actions.

### Task 1: Add Playback Model Types

**Files:**
- Create: `CineCam\Models\Playback\PlaybackEnums.cs`
- Create: `CineCam\Models\Playback\CameraKeyframe.cs`
- Create: `CineCam\Models\Playback\EntityBinding.cs`
- Create: `CineCam\Models\Playback\TimelineClip.cs`
- Create: `CineCam\Models\Playback\TimelineTrack.cs`
- Create: `CineCam\Models\Playback\CineTimelineDocument.cs`
- Modify: `CineCam\CineCam.csproj`

- [x] Add `PlaybackEnums.cs` with these stable enum names:

```csharp
namespace CineCam.Models.Playback
{
    public enum TimelineTrackType { Camera, EntityAttachment, Animation, Marker }
    public enum PlaybackState { Stopped, Playing, Paused, Scrubbing }
    public enum InterpolationMode { Hold, Linear, SmoothStep, EaseInOut }
    public enum EntityBindingKind { None, LocalPlayer, Npc, Vehicle, SceneObject, TransformPath }
    public enum CameraOutputRole { Main, Preview, Aux }
}
```

- [x] Add `CameraKeyframe.cs` with serializable transform/FOV data:

```csharp
using CineCam.Models;
using Newtonsoft.Json;
using UnityEngine;

namespace CineCam.Models.Playback
{
    public sealed class CameraKeyframe
    {
        public float Time { get; set; }
        public Vector3JsonConverter Position { get; set; }
        public QuaternionJsonConverter Rotation { get; set; }
        public float FieldOfView { get; set; }

        [JsonConstructor]
        public CameraKeyframe(float time, Vector3JsonConverter position, QuaternionJsonConverter rotation, float fieldOfView)
        {
            Time = time;
            Position = position;
            Rotation = rotation;
            FieldOfView = fieldOfView;
        }

        public CameraKeyframe(float time, Vector3 position, Quaternion rotation, float fieldOfView)
        {
            Time = time;
            Position = new Vector3JsonConverter(position);
            Rotation = new QuaternionJsonConverter(rotation);
            FieldOfView = fieldOfView;
        }
    }
}
```

- [x] Add model files for `EntityBinding`, `TimelineClip`, `TimelineTrack`, and `CineTimelineDocument` with constructor defaults that produce a valid empty camera timeline named `Untitled`.
- [x] Add all new model files to the explicit `<Compile Include=... />` list in `CineCam.csproj`.
- [x] Run `dotnet build .\CineCam.csproj -c Il2cpp -p:AutomateLocalDeployment=false -v:q -clp:ErrorsOnly`.
- [x] Expected result: build succeeds with 0 errors.

### Task 2: Add Timeline Repository

**Files:**
- Create: `CineCam\Services\Playback\TimelineRepository.cs`
- Modify: `CineCam\CineCam.csproj`
- Test: `CineCam.Tests\Playback\TimelineRepositoryTests.cs`

- [x] Create a repository that stores timelines under `UserData\CineCam\Timelines`, sanitizes filenames the same way `CameraShotManager` sanitizes shot names, and round-trips `CineTimelineDocument` through JSON.
- [x] Add pure tests for save/load/list/delete against a temporary directory constructor overload.
- [x] Keep `CameraShotManager` intact for existing shot compatibility.
- [x] Run test project when created, then run the IL2CPP mod build.
- [x] Expected result: repository tests pass and CineCam builds with 0 errors.

### Task 3: Add Migration From Existing Shots And Sequences

**Files:**
- Create: `CineCam\Services\Playback\LegacyShotSequenceImporter.cs`
- Modify: `CineCam\Services\CameraShotManager.cs`
- Test: `CineCam.Tests\Playback\LegacyShotSequenceImporterTests.cs`

- [x] Convert saved `CameraShot` entries into a single camera track with ordered keyframes.
- [x] Convert `CameraSequence.ShotNames` into a timeline whose clip/keyframe timing uses `DefaultTransitionDuration` and `DefaultHoldDuration`.
- [x] Preserve old shot and sequence files; do not rewrite or delete legacy JSON during import.
- [x] Expected result: existing user data remains usable, and imported timelines can be saved as new timeline documents.

---

## Phase 2: Playback Engine Foundation

**Objective:** Build deterministic play/pause/scrub/stop evaluation that later spline and dolly features can reuse.

### Task 4: Add Playback Clock

**Files:**
- Create: `CineCam\Services\Playback\PlaybackClock.cs`
- Test: `CineCam.Tests\Playback\PlaybackClockTests.cs`

- [x] Implement a clock with `Play()`, `Pause()`, `Stop()`, `ScrubTo(float time)`, `Tick(float deltaSeconds)`, `LoopEnabled`, `PlaybackSpeed`, `CurrentTime`, `Duration`, and `State`.
- [x] Use clamped time for non-loop playback and wrap-around time for loop playback.
- [x] Test play, pause, stop reset, scrubbing, loop wrap, and playback speed.
- [x] Expected result: clock behavior is deterministic without Unity runtime dependencies.

### Task 5: Add Camera Timeline Evaluator

**Files:**
- Create: `CineCam\Services\Playback\CameraTimelineEvaluator.cs`
- Test: `CineCam.Tests\Playback\CameraTimelineEvaluatorTests.cs`

- [x] Evaluate the active camera track at a given time.
- [x] Support `Hold`, `Linear`, `SmoothStep`, and `EaseInOut`.
- [x] Return a plain result object with `Position`, `Rotation`, `FieldOfView`, and source keyframe IDs.
- [x] Test exact keyframe evaluation, between-keyframe interpolation, before-first behavior, after-last behavior, and single-keyframe behavior.
- [x] Expected result: evaluator can be reused by live camera rigs and future spline evaluators.

### Task 6: Add Timeline Playback Controller

**Files:**
- Create: `CineCam\Services\Playback\TimelinePlaybackController.cs`
- Modify: `CineCam\Services\CameraShotPlaybackController.cs`
- Modify: `CineCam\Managers\CinematicCameraManager.cs`

- [x] Add controller methods: `LoadDocument`, `Play`, `Pause`, `Stop`, `ScrubTo`, `StepFrame`, `SetLoop`, `SetPlaybackSpeed`, `CaptureCameraKeyframe`.
- [x] Move coroutine ownership out of `CameraShotPlaybackController`; playback should update from `CinematicCameraManager.OnUpdate()` or a service update method.
- [x] Keep existing public methods like `ToggleCameraSequence()`, `LoadShot(CameraShot shot)`, and `SaveShotWithName(...)` as compatibility wrappers.
- [x] Run IL2CPP build after the compatibility bridge compiles.
- [x] Expected result: existing UI buttons still compile, but playback now has reusable state and timeline commands.

---

## Phase 3: Replay-Editor UX Inside Existing Editor

**Objective:** Move from hotkey-heavy control to a clear replay-editor UI while preserving F1 as the clean capture toggle.

### Task 7: Add Bottom Timeline Region

**Files:**
- Create: `CineCam\UI\Timeline\TimelinePanel.cs`
- Create: `CineCam\UI\Timeline\TransportBar.cs`
- Create: `CineCam\UI\Timeline\TimelineClipView.cs`
- Modify: `CineCam\UI\EditorUI.cs`
- Modify: `CineCam\CineCam.csproj`

- [x] Add a bottom-docked timeline region to the existing `CineCamEditorUI` canvas.
- [x] Keep the current top toolbar and panel container.
- [x] Hide the timeline whenever `EditorUI.ShowUI` is false.
- [x] Add transport controls: play, pause, stop, loop toggle, previous keyframe, next keyframe, current time field, duration label, and speed dropdown.
- [x] Expected result: F1 hides every editor control, including timeline controls, with no separate overlay left behind.

### Task 8: Reframe ShotPanel As Asset Browser

**Files:**
- Modify: `CineCam\UI\Panels\ShotPanel.cs`
- Modify: `CineCam\UI\Panels\HelpPanel.cs`

- [x] Keep save/load/delete, but add `Add To Timeline` for selected shots.
- [x] Add `Capture Keyframe` beside save shot when an active timeline exists.
- [x] Reduce reliance on F7/F10/F11 style controls in visible help copy.
- [x] Keep hotkeys as optional advanced shortcuts only where they do not conflict with typing in UI input fields.
- [x] Expected result: normal users can operate playback through visible controls instead of memorizing hotkeys.

### Task 9: Add Timeline Selection And Scrubbing

**Files:**
- Modify: `CineCam\UI\Timeline\TimelinePanel.cs`
- Modify: `CineCam\Services\Playback\TimelinePlaybackController.cs`

- [x] Clicking the timeline ruler scrubs playback time.
- [x] Dragging the playhead updates camera preview while paused.
- [x] Selecting a clip/keyframe updates the inspector area in `ShotPanel` or a new compact inspector region.
- [x] Expected result: timeline editing feels like a game replay editor instead of a debug panel.

---

## Phase 4: Entity Binding And Attached Cameras

**Objective:** Allow timeline tracks and cameras to bind to entities beyond the local player.

### Task 10: Add Entity Registry Contracts

**Files:**
- Create: `CineCam\Services\Entities\IEntityResolver.cs`
- Create: `CineCam\Services\Entities\CineEntityRegistry.cs`
- Create: `CineCam\Services\Entities\PlayerEntityResolver.cs`
- Create: `CineCam\Services\Entities\SceneObjectEntityResolver.cs`
- Modify: `CineCam\CineCam.csproj`

- [x] Resolve `EntityBinding` to a live `Transform` through small resolver classes.
- [x] Start with `LocalPlayer` and explicit `TransformPath`.
- [x] Add null-safe resolution results so playback can show unresolved bindings without throwing.
- [x] Expected result: camera/evaluator code can request targets without knowing Schedule One object types.

### Task 11: Attach Camera Keyframes To Entities

**Files:**
- Modify: `CineCam\Models\Playback\CameraKeyframe.cs`
- Modify: `CineCam\Services\Playback\CameraTimelineEvaluator.cs`
- Modify: `CineCam\Services\Playback\TimelinePlaybackController.cs`

- [x] Add optional `EntityBinding` and local offset transform fields to camera keyframes or clips.
- [x] Evaluate attached camera transforms relative to the resolved entity transform.
- [x] If a binding is unresolved, hold the last valid transform and surface a warning in playback state.
- [x] Expected result: future NPC/player/vehicle follow shots share one binding model.

---

## Phase 5: Camera Rig And Multi-Display Foundation

**Objective:** Support multiple active camera outputs without coupling all playback to `PlayerCamera`.

### Task 12: Add Cine Camera Rig Manager

**Files:**
- Create: `CineCam\Services\Cameras\CineCameraRig.cs`
- Create: `CineCam\Services\Cameras\CameraRigManager.cs`
- Modify: `CineCam\Managers\CinematicCameraManager.cs`

- [x] Create managed camera rigs from the active player camera settings.
- [x] Support roles: `Main`, `Preview`, `Aux`.
- [x] Allow playback to drive one selected rig first, then expand to multiple rigs.
- [x] Ensure all spawned cameras are named, hidden from save persistence where possible, and destroyed/disabled on scene unload.
- [x] Expected result: a timeline can target a CineCam rig without mutating the player camera directly everywhere.

### Task 13: Add Multi-Display Controller

**Files:**
- Create: `CineCam\Services\Cameras\MultiDisplayController.cs`
- Modify: `CineCam\Services\Cameras\CameraRigManager.cs`
- Modify: `CineCam\UI\Timeline\TimelinePanel.cs`

- [x] Detect `Display.displays.Length`.
- [x] Activate displays `1..n-1` once per process when the user enables multi-display output.
- [x] Assign camera rigs to `Camera.targetDisplay` values.
- [x] Expose status in UI: `Single display`, `Display 2 active`, `Display unavailable`, or `Activation attempted`.
- [x] Expected result: multi-camera output is an opt-in foundation and does not break single-monitor users.

---

## Phase 6: Animation Control Foundation

**Objective:** Add a safe adapter path for discovering and triggering animations from selected entities.

### Task 14: Add Animation Adapter

**Files:**
- Create: `CineCam\Services\Animation\AnimationControlService.cs`
- Create: `CineCam\Services\Animation\AnimationTargetRegistry.cs`
- Create: `CineCam\Models\Playback\AnimationActionClip.cs`
- Modify: `CineCam\CineCam.csproj`

- [x] Discover `Animator` and legacy `Animation` components from resolved entity transforms.
- [x] Add adapter methods: `ListClips`, `Play`, `CrossFade`, `Stop`, and `SampleAtNormalizedTime` where supported.
- [x] Use Schedule One-specific animation classes only after local generated assemblies are inspected and the target surfaces are confirmed.
- [x] Expected result: timeline animation actions can be represented without hardcoding one game class prematurely.

### Task 15: Add Animation Timeline Actions

**Files:**
- Modify: `CineCam\Models\Playback\TimelineTrack.cs`
- Modify: `CineCam\Services\Playback\TimelinePlaybackController.cs`
- Modify: `CineCam\UI\Timeline\TimelinePanel.cs`

- [x] Add animation tracks that bind to `EntityBinding`.
- [x] Trigger animation clips when the playhead enters an action clip.
- [x] Avoid repeated triggers while the playhead remains inside the same clip.
- [x] Expected result: users can stage animation playback later without requiring camera playback code changes.

---

## Phase 7: Compatibility, Migration, And Cleanup

**Objective:** Preserve existing CineCam behavior while moving users toward the new timeline model.

### Task 16: Keep Legacy Commands Working

**Files:**
- Modify: `CineCam\Managers\CinematicCameraManager.cs`
- Modify: `CineCam\Services\CameraShotPlaybackController.cs`
- Modify: `CineCam\UI\Panels\HelpPanel.cs`

- [x] Keep `SaveShotWithName`, `QuickSaveCameraShot`, `LoadShot`, and `ToggleCameraSequence` callable.
- [x] Route old sequence playback into a generated timeline document.
- [x] Log one clear message when legacy sequence playback is auto-migrated.
- [x] Expected result: existing users do not lose saved shots or current basic sequence behavior.

### Task 17: Remove Hotkey Sprawl From Primary UX

**Files:**
- Modify: `CineCam\Core.cs`
- Modify: `CineCam\Services\InputManager.cs`
- Modify: `CineCam\UI\Panels\HelpPanel.cs`

- [x] Keep F1 as the editor visibility toggle.
- [x] Keep essential emergency controls like Escape for stopping playback/exiting camera mode.
- [x] Move normal playback operations to transport buttons.
- [x] Ignore cinematic hotkeys while UI input fields are focused.
- [x] Expected result: editor UX feels like a replay editor, while capture mode remains clean.

---

## Phase 8: Verification And Release Readiness

**Objective:** Validate each layer without mixing build failures, runtime smoke tests, and UX tests into one opaque step.

### Task 18: Build And Test Checkpoints

**Files:**
- Modify: `CineCam.Tests\CineCam.Tests.csproj`
- Modify: `CineCam\CineCam.csproj`

- [x] After each model/service task, run pure tests for `CineCam.Tests`.
- [x] After each mod-facing task, run `dotnet build .\CineCam.csproj -c Il2cpp -p:AutomateLocalDeployment=false -v:q -clp:ErrorsOnly`.
- [x] When Mono references are available again, add the matching Mono build checkpoint as a separate sequential command.
- [x] Expected result: failures identify the phase that introduced them.

### Task 19: Runtime Validation Plan For Later Approval

**Files:**
- Create: `CineCam\docs\shot-playback-runtime-validation.md`

- [x] Document manual runtime checks separately from implementation:
  - Load native save into `Main`.
  - Press F1 and verify editor/timeline appears.
  - Hide F1 and verify capture view is clean.
  - Capture keyframes.
  - Play, pause, scrub, stop.
  - Attach camera to local player.
  - Enable multi-display on a machine with multiple displays.
  - Trigger one animation action on a disposable target.
- [x] Do not run runtime smoke tests unless the user explicitly asks for runtime validation.
- [x] Expected result: build-only and runtime validation remain clearly separated.

---

## Execution Order

1. Phase 1: timeline models, repository, legacy importer.
2. Phase 2: playback clock, evaluator, controller bridge.
3. Phase 3: bottom timeline UI and transport controls.
4. Phase 4: entity binding.
5. Phase 5: camera rigs and multi-display.
6. Phase 6: animation adapters and action tracks.
7. Phase 7: compatibility cleanup and hotkey reduction.
8. Phase 8: checkpointed validation docs.

## Risk Register

- **IL2CPP member shape drift:** Treat generated IL2CPP surfaces as the authority when using Schedule One-specific classes.
- **Multi-display runtime behavior:** `Display.Activate()` is one-way per session, so the first implementation must be opt-in and status-driven.
- **UI overlap:** The bottom timeline must reserve stable height and not fight draggable panels.
- **Animation side effects:** Animation controls can disturb game state; keep them opt-in, adapter-backed, and entity-scoped.
- **Saved data compatibility:** Never rewrite legacy shot/sequence files during import.

## Definition Of Done

- CineCam has serializable timeline documents with camera tracks and keyframes.
- Playback has play, pause, stop, scrub, loop, speed, and deterministic evaluation.
- The editor has a bottom replay timeline and transport bar hidden by F1.
- Existing shot save/load and sequence commands still work through compatibility paths.
- Entity bindings support at least local player and explicit transform path.
- Camera rigs can be created and assigned to displays without breaking single-display users.
- Animation actions have a safe adapter foundation.
- IL2CPP build passes with `AutomateLocalDeployment=false` after each phase.
