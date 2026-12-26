# GHOST PROTOCOL — Unity handoff

Updated 26 December 2026 · Windows · Unity 6000.0.76f1 · branch `main`

## Start here

Open `C:\Users\abhij\Documents\GitHub\GHOST-PROTOCOL` and use `Assets/Abandoned_Asylum/Show.unity`. The player uses Unity's Input System and a gamepad. The user wants direct project edits, matching UI, short updates and economical use of credits. Preserve existing puzzles, controls, scoring, clues and restart behavior. This handoff is a snapshot. The last development request was to resolve merge conflicts. No further gameplay change was requested.

**Protect the local scene before syncing.** At handoff, `main` is at `6372485`, a completed merge of `d45e87b` (classroom + morgue) and `687769a` (surgery update). Git reports no unmerged files or pending merge. The locally recorded `origin/main` is two commits ahead at `37c73cc`, including `eb07c99`. Those changes affect surgery, audio and the same scene. No pull, push or reset was performed for this handoff.

The only modified tracked file at inspection was `Show.unity`. Its unstaged changes include a 27-line `roomOne` settings block, four Asylum prefab removal entries and whitespace. Keep these edits. Check for unsaved Unity changes as well. Run these first in PowerShell.

```powershell
git status -sb
git ls-files -u
git log -3 --oneline --decorate
git diff -- Assets/Abandoned_Asylum/Show.unity
git diff HEAD origin/main -- Assets/Abandoned_Asylum/Show.unity
```

If asked to sync, preserve the current scene separately first. Compare Unity object IDs and prefab overrides on both sides. Avoid choosing one whole scene version. Keep asset files with their original .meta GUIDs. Avoid running room-building menu items over populated rooms.

## What is in the game

### Morgue — identify the body

- `Assets/MorgueCase/MorgueIdentification.cs` owns the report, three bodies, comparison, confirmation, attack, retry and success event. The scene object is `Morgue - Accident identification` near (28.03, -3.84, -3.58). The monster is The Orderly. The generic patient notes and surgery manager belong to other mechanics.
- X / Square reads or inspects. Hold Y / Triangle to compare after reading. A / Cross selects and confirms. B / Circle cancels or retries with a different report. A correct match invokes `onIdentified`.
- `OrderlyRig.cs` skins private copies of the uniform and bandaged head at runtime. `OrderlyEncounter.cs` drives tracking, breathing, jaw and claws, windup, camera lunge, second bite, lighting and blackout. The attack lasts 2.24 seconds in unscaled time. It restores the lens, player visibility and light before death. Keep the shared prefab under `Assets/TheOrderly/` intact. The rig expects `Uniform` and `Neck/Bandaged Head`.
- Keep the scene's `snap` and `attackSound` references to `Assets/HorrorTeacher/Audio/Throat.wav` and `Assets/MorgueCase/Intake.wav`. The older script simply moved the whole monster toward the camera. That version would lose the new attack.

### Classroom — Room 7

- `Assets/Scripts/Room7TestPaper.cs` drives four questions in 60 seconds. `Assets/HorrorTeacher/HorrorTeacher.prefab` starts behind the desk at (30.17, 3.815, 4.19). Its `HorrorTeacher.cs` controls the encounter and `ExaminerRig.cs` handles gaze, blinking, the jaw pose through animation, tendrils and disappearance. Mesh and materials are in `Art/`, clips and controller in `Motion/`, sounds in `Audio/`.
- The teacher faces away, turns, taps the desk and moves when unseen. Opening the paper pauses game time. Keep the Animator and encounter on unscaled time. Correct answers pause movement, wrong ones trigger anger and advance, the final question focuses the eyes and the last ten seconds increase aggression. A perfect score dissolves the teacher. Failure or timeout triggers a scare before death.
- Keep the teacher prefab root 258244346, paper's teacher reference 258244347, disabled prior classroom monster and disabled unassigned duplicate door component. The working hinge still opens. Show is enabled in Build Settings for restart.

### Other rooms

- `Assets/Scripts/StockroomHunt.cs` controls the shelf maze. The monster keeps chasing after the last medical kit until the player clears the entrance. Check the restart marker orientation and trigger boundaries if changing the layout.
- `Assets/Mortician/` contains the surgery room logic. Check `MorticianRoom.cs`, `TheatreRules.cs`, `TheatrePuzzles.cs` and `MorticianView.cs` against the incoming revision before editing. `Assets/Scripts/FpsScript.cs` defines PlayerMovement. `EquipmentSelection.cs` handles the original instrument selector and left/right arrows.
- `Assets/Room8Supper.cs` and `Assets/GluttonActor.cs` handle the canteen. Keep this encounter separate from the morgue. The merge retained incoming canteen and surgery work.

## Verification and next checks

Before the merge, Unity Play Mode tests with a simulated gamepad passed all three wrong-body stations, report gating, comparison, cancel, death, camera restoration, retry and correct identification. Classroom tests passed entry, tapping, unseen movement, correct and wrong answers, the full 60-second timeout, two restarts and perfect-score cleanup. Temporary test harnesses were removed. Local evidence may remain in ignored `Logs/Mortuary/Run2.txt`, `Logs/Orderly0_4.png`, `Logs/Head.png` and `Logs/ExTest3.txt`.

The resolved scene was checked for unique object IDs and dangling local references. **The merged game has not been revalidated in Play Mode or a standalone build.** If resuming development, first check the Unity Console and run the relevant Play Mode test from a saved scene. Existing Tools menu entries include Test Morgue Identification, Test Mortician in Play Mode and Test Room 8 in Play Mode. Also verify the classroom restart and stockroom exit when touching the scene. Physical controller testing remains open.

The companion Obsidian note is `GHOST PROTOCOL/Next chat handoff` in Abz Vault. Keep the two copies aligned when updating this snapshot.
