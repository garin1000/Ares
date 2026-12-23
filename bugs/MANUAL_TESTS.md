# Manual tests

Open checks for fixes that unit tests can't fully cover. Build first: Debug output is in `bin\Debug` (the `Libraries\` files must be copied in), or build the installer.

Work on test data only: a copy of a project and a test music/sounds directory set in the Editor's settings, never the real library.

File Explorer checks (F*) change files on disk and the tags database. Before any of them, set **both** the music and the sounds directory in the Editor's settings to empty test folders (e.g. `C:\AresTest\Music` and `C:\AresTest\Sounds`). The tags database is the file `Ares.sqlite` in the music directory; the Editor switches to (and creates) `C:\AresTest\Music\Ares.sqlite` as soon as the setting changes, so your real tags database is not touched. Set the directories back afterwards.

When an entry passes, tell Claude; the entry is then deleted (the issue stays documented in its file under [issues/](issues/), e.g. `issues/F1.md`, and in the commit). If a step fails, note what happened under the step.

## F1: library root protected, no drag & drop inside the File Explorer (`b2ee394`)

1. Right-click "Music": Delete and Cut are greyed out.
2. Select "Music" and press Ctrl+X, then right-click a subfolder > Paste: nothing is moved.
3. Ctrl+click a file and the root, then right-click: Delete and Cut are greyed out. With only the file selected, they are enabled.
4. Drag a file onto another folder in the same explorer: the cursor shows "not allowed", and nothing moves on drop. Same from the Music explorer into the Sounds explorer.
5. Drag a file into an element editor (e.g. a random playlist): the file is still added.
6. Drag a file from Windows Explorer into a folder of the File Explorer: it is still copied or moved in.
7. Right-click a normal file > Delete: it still asks and deletes.
8. Drag the test music folder itself from Windows Explorer onto the Sounds explorer: the cursor shows "not allowed" and nothing is moved. After the drag, press F5 in Windows Explorer: the music folder and its files are still there.

## E1: Delete key in element lists (`f52a6c1`)

1. Create a random playlist `[A, B, C, D]`, select B, press Delete: the list shows `[A, C, D]`. Save, close and reopen the project: still `[A, C, D]`.
2. Select the last row, press Delete: no error, and it's removed.
3. Select B in `[A, B, C, D]` and press Delete twice: B, then C are removed. After each Delete, the row that moved into place is selected. Same after Delete and Cut from the context menu.
4. Hide the name column via the column header's right-click menu, then delete a row: no error.
5. Ctrl+Z: the element comes back.
6. Repeat step 1 in a sequential list, a parallel list and a macro.
7. Double-click into the chance column of a random playlist and press Delete while editing: it only edits the text, no row is removed.

## U1 + U2: edits after Undo are new undo steps, unsaved flag stays correct (`49ecde7`)

Use a random playlist editor: it has the volume sliders ("Sets global music volume", disabled until that box is ticked), the delay and the repeat controls.

Saving right after a slider/text edit and then editing the same control again is checked in the U8 section below.

1. Open a project. In the random playlist editor tick "Sets global music volume", then change the fixed delay value, then save. Move the music volume slider, press Ctrl+Z, move the slider again: Undo is enabled, Redo is disabled, the title shows `*`, and closing the project asks to save.
2. Ctrl+Z: the slider goes back to the value before the second move.
3. Move the slider, save (no `*`), press Ctrl+Z, move the slider again: the title shows `*` and closing the project asks to save. Save, close, reopen: the project has the last slider value.
4. Make three changes (e.g. slider, delay, repeat count), save, press Ctrl+Z once, make a different change: the title shows `*` and closing asks to save.
5. Repeat step 1 with the fixed delay value, the repeat count, and in a file editor (double-click a file in the playlist) with the fade-in time, the cue-in time and renaming the file element. Each time: make some other change and save, then change the control, Ctrl+Z, change it again, and check Undo/Redo and the save prompt as in step 1.
6. Change the fixed delay value, then move the volume slider several times in a row, then press Ctrl+Z once: all the slider moves are undone together, as before, and the delay keeps its new value.

## U8: first edit after saving is a new undo step (`e1e1013`)

Use the random playlist editor as in U1 + U2, with "Sets global music volume" ticked.

1. Move the music volume slider, save (no `*`), move the same slider again: the title shows `*` and closing the project asks to save. Save, close, reopen: the project has the last slider value.
2. Move the slider, save, move it again, press Ctrl+Z once: the slider goes back to the saved value (not further), and the title shows no `*`.
3. Repeat step 1 with the fixed delay value, the repeat count, and in a file editor (double-click a file in the playlist) with the fade-in time, the cue-in time and renaming the file element.
4. After a save, move the slider several times in a row, then press Ctrl+Z once: all moves since the save are undone together.

## T1: dragging an element onto itself doesn't delete it (`2a0016c`)

Use a mode with two sequential lists A and B, where A contains a random playlist C.

1. In the Project Explorer, click A, move the mouse a few pixels so a drag starts, and release over A: the cursor shows "not allowed", A and its content stay, and the title shows no new `*`.
2. Expand A and drag A onto C: "not allowed", nothing changes.
3. Click B, Ctrl+click A, release Ctrl before dragging, then drag both onto C: "not allowed", nothing changes.
4. Drag A onto B: A is moved into B as before (gone from the mode, appears under B).
5. Drag a mode element onto another mode: it is moved as before.
6. Click A, start the drag without Ctrl, then press Ctrl while hovering over A: the copy cursor shows. Release the mouse: a copy of A appears inside A, and A stays.

## T2: drag-move keeps elements that couldn't be dropped (`2c23e8b`)

Use three modes A, B and C, where B contains a mode element E (e.g. a sequential list).

1. In the Project Explorer, click mode A, Ctrl+click E under B, release Ctrl, then drag both onto mode C: E is moved to C (gone from B, appears under C), and mode A is still there with its content.
2. Ctrl+Z until E is back under B and gone from C: mode A was never affected.
3. Drag mode A alone onto mode C: the "no droppable elements" message shows, and A stays.
4. Drag E onto mode C: it is moved as before.
5. Ctrl+Z until E is back under B and gone from C (a move is two undo steps). Add a second mode element F to B. Select E and F, drag both onto mode C: both are moved as before. (Don't drop modes onto the project node: that is X5.)

## X1: undoing a tree delete inside a container restores the right element (`47d3a54`)

Use a mode with a sequential list L. Open L's editor and add a music file F, then add a sequential list S to L (e.g. via the Project Explorer's context menu on L), so L contains `[F, S]`.

1. In the Project Explorer, delete S under L, then press Ctrl+Z: S is back under L in the tree, and L's editor shows `[F, S]` (F once, not twice).
2. Save, close and reopen the project: L still contains `[F, S]`.
3. Make L contain `[S1, F, S2]`: start with an empty L, add a sequential list S1 via the context menu on L in the Project Explorer, drag a music file F from the File Explorer into L's editor below S1, then add a sequential list S2 via the context menu on L (it is appended at the end). Delete S2 in the tree, Ctrl+Z: L's editor shows `[S1, F, S2]` and the tree shows S1 and S2 under L.
4. Ctrl+Y (redo): S2 is removed again, L shows `[S1, F]`. Ctrl+Z: `[S1, F, S2]`.
5. Delete a list in a container without file elements, Ctrl+Z: it comes back at its old position, as before.

## U3: editing one file's volume doesn't change other files (`016e477`)

Use a random playlist with music files A and B, both with fade-in 0 and volume 100.

1. Select rows A and B, Effects > Volume, set volume 70, OK. Double-click A to open its file editor and change the fade-in time: B's fade-in stays 0 (open B's editor to check), and A and B both keep volume 70.
2. Ctrl+Z once: only A's fade-in goes back to 0, both files keep volume 70. Ctrl+Z again: both go back to volume 100.
3. In A's file editor, change the fade-in several times in a row, then Ctrl+Z once: all fade-in changes are undone together, as before.

## F2: copying never overwrites same-named files (`b35ceec`)

First switch to the test music/sounds directories as described at the top (the tags database must be `C:\AresTest\Music\Ares.sqlite`). In the test music directory, create folders `AlbumA` and `AlbumB`, each with a different file named `01 Intro.mp3` (copies of two different short songs). Give the two files different tags in the Editor's tag editor.

1. In the Music File Explorer, right-click `AlbumA\01 Intro.mp3` > Copy, right-click `AlbumB` > Paste: `AlbumB` now shows `01 Intro.mp3` and `01 Intro (2).mp3`. Play both: `01 Intro.mp3` is still AlbumB's song, `01 Intro (2).mp3` is AlbumA's song.
2. Paste again into `AlbumB`: `01 Intro (3).mp3` appears, the others are unchanged.
3. The tags of `AlbumB\01 Intro.mp3` are unchanged. `01 Intro (2).mp3` has AlbumA's tags.
4. Create `AlbumA\Battle` and `AlbumB\Battle`, each with a different `Drums.mp3`. Copy `AlbumA\Battle` and paste it into `AlbumB`: a folder `Battle (2)` with AlbumA's `Drums.mp3` appears, and `AlbumB\Battle\Drums.mp3` is unchanged.
5. Drag `01 Intro.mp3` from `AlbumA` in Windows Explorer onto `AlbumB` in the Music File Explorer and hold Ctrl while releasing (copy): `01 Intro (4).mp3` appears, nothing is replaced.
6. Copy `AlbumA\01 Intro.mp3` and paste it into `AlbumA` itself: nothing happens, as before.
7. Cut `AlbumA\01 Intro.mp3` and paste it into `AlbumB`: the move still fails with an error and nothing is overwritten (moves are not renamed; see F3).

## F3: a move that fails part-way keeps tags and project paths of the moved files (`146aa1b`)

First switch to the test music/sounds directories as described at the top (the tags database must be `C:\AresTest\Music\Ares.sqlite`). In the test music directory, create folders `AlbumA` with `a.mp3` and `b.mp3` (copies of two short songs) and `AlbumB` with a different `b.mp3`. Give `AlbumA\a.mp3` and `AlbumA\b.mp3` a tag each in the Editor's tag editor. Open a test project with a random playlist that contains `AlbumA\a.mp3` and `AlbumA\b.mp3`.

1. In the Music File Explorer, click `AlbumA\a.mp3` first, then Ctrl+click `AlbumA\b.mp3` (the selection keeps the click order, and `a.mp3` must be moved first), Cut, right-click `AlbumB` > Paste: an error is shown because `AlbumB\b.mp3` exists. `a.mp3` is now in `AlbumB`, `b.mp3` is still in `AlbumA`, and `AlbumB\b.mp3` is unchanged.
2. The tag editor shows `a.mp3`'s tag on `AlbumB\a.mp3`, and `b.mp3`'s tag still on `AlbumA\b.mp3`. `AlbumB\b.mp3`'s tags are unchanged.
3. In the playlist, `a.mp3` plays (it now points to `AlbumB\a.mp3`) and so does `b.mp3`. The error window lists neither as missing. Save, close and reopen the project: both still play.
4. Cutting and pasting a single file into a folder without a conflict still moves it and adapts its tags and the playlist entry, as before.

Cancelling a move via the progress dialog is covered by a unit test only: moves within one drive are instant renames, so there is no time to press Cancel.

## F6: a File Explorer move marks the project as changed (`e32acd9`)

First switch to the test music/sounds directories as described at the top (the tags database must be `C:\AresTest\Music\Ares.sqlite`). In the test music directory, create folders `AlbumA` with `a.mp3`, `b.mp3` and `c.mp3` (copies of short songs) and an empty `AlbumB`. Open a test project with a random playlist that contains `AlbumA\a.mp3` and `AlbumA\b.mp3` (not `c.mp3`), and save it, so the title shows no `*`.

1. In the Music File Explorer, cut `AlbumA\a.mp3` and paste it into `AlbumB`: the title now shows `*`. In the playlist editor, hovering over the `a.mp3` row shows the tooltip `AlbumB\a.mp3`.
2. Close the project: it asks to save. Choose Yes, reopen the project: `a.mp3` plays and the error window doesn't list it as missing.
3. Make some other change (e.g. move the playlist's delay value), save, then cut `AlbumB\a.mp3` and paste it back into `AlbumA`: `*`. Press Ctrl+Z (the delay change is undone), then Ctrl+Y: the title still shows `*`, and closing still asks to save.
4. Save. Cut `AlbumA\c.mp3` (not used in the project) and paste it into `AlbumB`: the title shows no `*`.
5. Save. Copy `AlbumA\b.mp3` and paste it into `AlbumB`: no `*` (a copy changes no element paths).
6. Save. `AlbumB` now contains a `b.mp3` (the copy from step 5). Click `AlbumA\a.mp3` first, then Ctrl+click `AlbumA\b.mp3`, Cut, paste into `AlbumB`: the move fails with an error, but `a.mp3` was moved, so the title shows `*` and closing asks to save.
7. Save. Delete `AlbumB\b.mp3`, then drag `AlbumA\b.mp3` from Windows Explorer onto `AlbumB` in the Music File Explorer, without holding Ctrl (a move): the title shows `*`.
8. Create a second random playlist and drag `AlbumB\a.mp3` from the File Explorer into it, so both playlists use the same file. Save. Cut `AlbumB\a.mp3` and paste it into `AlbumA`: `*`, and in both playlist editors the `a.mp3` row's tooltip shows `AlbumA\a.mp3`. Save, close, reopen: `a.mp3` plays in both playlists and the error window lists nothing as missing.
9. In the first playlist editor tick "Sets global music volume", move the music volume slider and save. Cut `AlbumA\a.mp3` and paste it into `AlbumB`, then move the slider again and press Ctrl+Z once: the slider goes back to the saved value (not further), and the title still shows `*`.

Known limit: an open file editor for a moved file (double-click its playlist row) still shows the old path until it is reopened.

## F7: files can't be moved between the music and the sounds directory (`0c6b81d`)

First switch to the test music/sounds directories as described at the top (the tags database must be `C:\AresTest\Music\Ares.sqlite`). In the test music directory, create a folder `AlbumA` with `a.mp3` (a copy of a short song) and give it a tag in the Editor's tag editor. In the test sounds directory, create a folder `Doors` with `door.wav` (any short sound). Open a test project with a random playlist that contains `AlbumA\a.mp3` and a random playlist that contains `Doors\door.wav`, and save it, so the title shows no `*`.

1. In the Music File Explorer, cut `AlbumA\a.mp3`. In the Sounds File Explorer, right-click the root > Paste: an error message says files can't be moved between the music and the sounds directory. `a.mp3` is still in `AlbumA`, its tag is unchanged, the playlist entry still plays, and the title shows no `*`.
2. In the Sounds File Explorer, cut `Doors` (the folder), in the Music File Explorer paste it into `AlbumA`: same message, nothing is moved.
3. Drag `AlbumA\a.mp3` from Windows Explorer onto the Sounds File Explorer without holding Ctrl (a move): the cursor shows "not allowed" over the Sounds File Explorer. Release the mouse: nothing happens. Press F5 in Windows Explorer: `a.mp3` is still in `AlbumA`, with its tag, and the playlist entry still plays.
4. Repeat step 3, but hold Ctrl while releasing (a copy): `a.mp3` is copied into the sounds directory, the original keeps its tag, and the playlist entry still plays.
5. Copy `AlbumA\a.mp3` in the Music File Explorer and paste it into a folder of the Sounds File Explorer: it is copied, as before.
6. Switch the Editor to German, repeat step 1: the message is in German.
7. Cut `AlbumA\a.mp3` and paste it into the root of the Music File Explorer: it is still moved, keeps its tag, the title shows `*`, and the playlist entry plays (see F6).
8. Create an empty folder `AlbumB` in the test music directory. Drag `a.mp3` (now in the music root) from Windows Explorer onto `AlbumB` in the Music File Explorer without Ctrl: it is moved into `AlbumB` and keeps its tag; Windows Explorer (F5) shows it only in `AlbumB`, and no error appears.
9. Drag `AlbumB\a.mp3` from Windows Explorer onto `AlbumB` in the Music File Explorer without Ctrl (its own folder): nothing happens, and after F5 in Windows Explorer the file is still in `AlbumB`.
10. Drag the folder `AlbumB` from Windows Explorer onto itself in the Music File Explorer without Ctrl, and onto a subfolder of it (create one first): nothing is moved (for the subfolder, the "parent into child" message), and after F5 the folder and its files are still there.

## E3: dropping rows below the last row of an element list (`0e83eb5`)

Use a random playlist `[A, B, C, D]` whose editor is tall enough to show empty space below the last row.

1. Drag row B into the empty space below D and release: no error, the list shows `[A, C, D, B]`.
2. Ctrl+Z: the list is `[A, B, C, D]` again.
3. Click A, Shift+click B, then drag the selection (start on A or B) below the last row: `[C, D, A, B]`.
4. Ctrl+Z (back to `[A, B, C, D]`), then drag D onto row A: it is moved before A, as before: `[D, A, B, C]`.
5. Drag B onto a column header and release: no error (this used to crash too), B is appended at the end: `[D, A, C, B]`.
6. Save, close and reopen the project: still `[D, A, C, B]`.
7. Open a second random playlist `[X]` and drag X from its editor into the empty space below the last row of the first playlist: X is appended at the end of the first playlist (and removed from the second, since it was a move), as before.
8. Repeat steps 1 and 2 in a sequential list, a parallel list and a macro.

## E4 + E5: chance and delay edits in element lists are saved (`ac583c7`, `9bf23cc`)

Use a project with a random playlist `[A, B]`, a random list (the plain random container, not the playlist) with two elements, a background sounds element with a choice containing two sounds, a sequential list `[X, Y]` and a sequential playlist `[P, Q]` (music files). Save it, so the title shows no `*`.

Delays are edited without a double-click (that opens the element editor): click the delay cell to select it, then press F2 or click into it once more (or just start typing). Delay values are shown with a thousands separator: `1,500` in the English UI, `1.500` in the German one.

1. In the random playlist editor, double-click B's chance cell: it starts editing the number (B's file editor does not open). Set 30 and press Enter: the title shows `*`.
2. Double-click B's name cell: B's file editor opens, as before.
3. Ctrl+Z: B's chance shows its previous value. Ctrl+Y: 30 again. Save, close and reopen the project: B's chance is 30.
4. Hide the artist and album columns via the column header's right-click menu, then repeat step 1 with another value: it is saved too.
5. In the random list's editor and in the background-sound choice's editor, change an element's chance the same way: `*`, Ctrl+Z/Ctrl+Y work, and after save/close/reopen the value is kept.
6. In the sequential list editor, start editing Y's fixed delay (see above), type 1500 and press Enter: the cell shows `1,500` and the title shows `*`. Do the same with Y's random delay and 2500. Ctrl+Z: the random delay goes back, the fixed delay stays `1,500`. Ctrl+Y, save, close, reopen: Y has `1,500` / `2,500`.
7. Double-click a row in the sequential list: its element editor opens, as before.
8. Repeat step 6 in the sequential playlist, once with the artist and album columns shown and once with both hidden.
9. Save. Start editing a chance cell, then press Esc; then start editing it again and press Enter without changing the number: the title shows no `*`, and Undo stays as it was. Same for a delay cell.
10. In the random playlist `[A, B]`, delete A (Delete key), then double-click B's chance cell, type 55 but don't press Enter, and click the Undo toolbar button (or press Ctrl+Z): A is back, both chances keep their old values (no 55 anywhere), and Ctrl+Y deletes A again. Same in the sequential list with a delay.

## X2: Move Up/Down after undoing an add don't crash (`9c717e5`)

Use a mode with at least two elements.

1. Select the mode and add a random list (context menu): it is selected and Move Up is enabled. Press Esc to skip the rename, press Ctrl+Z, then click Move Up: no error, nothing moves. Click Move Down: no error, nothing moves.
2. Click the last element of the mode and click Move Up once. Then right-click the mode, add a new element, press Esc, and press Ctrl+Z twice (the add, then the move): no error; the moved element is back at its old position.
3. Ctrl+Y twice: the move and the add are redone, no error.
4. Click any element of the mode: Move Up/Down are enabled or disabled as before (Up disabled on the first element, Down on the last) and still move the element.
5. Undo an "add mode" with Ctrl+Z, then click Move Up and Move Down: no error.

## E6: Double-clicking a column header in an element list doesn't crash (`c65c65f`)

Use a project with a sequential list, a parallel list, a random playlist and a macro, each with at least two entries.

1. Open the sequential list's editor and double-click each column header (Name, the delay columns): no error, no element editor opens.
2. Do the same in the parallel list's editor and the macro's editor: no error, nothing opens.
3. In the random playlist editor, click B's chance cell so it is the current cell, then double-click the Chance column header: no error, and B's chance does not go into edit mode. Double-click the Name header: no error, nothing opens.
4. Double-click a row in each of the four editors: the element editor (macro: the command dialog) opens as before; in the random playlist, double-clicking a chance cell still edits the chance.

## T4: setting a key keeps the trigger's stop/fade settings (`2a32807`, `f051e47`)

Use a mode with a mode element E (e.g. a random playlist) and a second mode element G without a key that plays music (e.g. a music playlist).

1. Open E's trigger editor: set key F5, tick "Stop music" and "Stop sounds", choose "Fade out, then in" with 2000 ms, tick "Fade out looped sounds" with 1500 ms. Close the editor.
2. Select E in the Project Explorer, press F3 and choose F6: reopen E's trigger editor, it shows key F6 and still all settings from step 1.
3. Ctrl+Z: E's trigger editor shows key F5 with all settings from step 1. Ctrl+Y: F6 again, settings unchanged.
4. Right-click E > "Set key", choose F7: same as step 2, with F7.
5. Press F3 on E and press Delete in the key dialog (removes the key): E's trigger editor shows no key, and the stop/fade settings are still those from step 1.
6. Open G's trigger editor (G has no key): choose "Crossfading" with 3000 ms and click the "apply to all" button right of the music fading time (this also sets crossfading 3000 ms on E). Close the editor. Press F3 on G and choose F8: G's trigger editor shows key F8 and still "Crossfading" with 3000 ms (before the fix: "No fading").
7. Save, close and reopen the project: G has key F8 with "Crossfading" 3000 ms, E has no key and "Crossfading" 3000 ms.

## U5: OK in an effect dialog during preview keeps the change (`299aecc`)

Use a sequential list with a file A (volume 100, pitch off), and with a second, short sound file B (1–2 s).

1. Right-click A > Effects > Volume, set 50, click Play: A plays quieter. Click Stop, then Cancel: A's volume is still 100.
2. Open the Volume dialog again, set 50, click Play, and click OK while A is still playing: playback stops, A's volume is 50. Wait a few seconds: it stays 50. Ctrl+Z: 100. Ctrl+Y: 50.
3. Open the Volume dialog again, set 30, click Play, and click Cancel while A is playing: playback stops, A's volume stays 50.
4. Repeat step 2 with Pitch, Balance, Volume (dB), Tempo, Reverb and Speakers: OK during preview keeps the new value, and Cancel during preview keeps the old one.
5. Best effort, the timing is hard to hit by hand, so a pass doesn't prove the race was reached: open the Volume dialog on B, set 40, click Play, and click OK right when B ends (try a few times): B's volume is 40 every time, and the project shows unsaved changes.

## W4: stored volumes are applied when the Editor starts (`ea85745`)

Use a music file M and a sound file S that are easy to hear, and no element that sets its own volumes.

1. In the volume window, set Music to 20 and Sounds to 20 (Overall unchanged). Close the Editor.
2. Start the Editor: the volume window shows Music 20 and Sounds 20. Play M from the File Explorer: it plays quietly (before the fix: full volume). Move the Music slider by one step: no audible jump in volume.
3. Play S: it plays quietly as well, and moving the Sounds slider by one step causes no jump.
4. Set Overall to 40 and close the Editor. Windows may remember the Editor's own volume, so start the Editor, open the Windows volume mixer, set the Editor's volume there to 100, then close and restart the Editor: the mixer shows the Editor at 40 again, and M plays quietly.
5. Close the volume window (View menu, untick Volumes), close and restart the Editor without opening it: M and S still play at the stored volumes.
6. Reset the sliders to your usual values.

## S1 + S5: package import (project name, entries outside the library) (`bbbaf3e`, `430107c`)

Use a test library (copy of a few files), not the real one: point the Editor's music and sounds directories to e.g. `C:\AresTest\Music` and `C:\AresTest\Sounds`.

1. S1: create a small project with one music file, save it as `Music night.ares`, export it (File > Export), then import the `.apkg` into a new location: the import works and the project opens (before the fix: "invalid import file").
2. Export and import a normal project with music, sounds and tags: everything is imported as before, files land in the same subfolders, tags are kept.
2a. Playlist: in the test music folder, create `Lists\party.m3u` with the line `..\Rock\a.mp3` (and the file `Rock\a.mp3`), add the playlist to a project, export and import it into a fresh test library: the import works and `Rock\a.mp3` is there.
3. S5 (needs 7-Zip): open a copy of the exported `.apkg` with 7-Zip and add a file under the name `Music\..\..\evil.txt` (7-Zip: rename an added file to that path inside the archive). Import it: the Editor reports "invalid import file", and no `evil.txt` appears next to `C:\AresTest`, and no other file of the package was written.

## IMG2: background image on the screen chosen in the Windows Controller (`c39e3f9`, `11ae462`, `a7b1fbf`, `5d9927d`)

Set the images directory to a test folder such as `C:\AresTest\Images` with a few images, one very large image (8000x6000) and one corrupt file (a renamed .txt). Use a PC with a second monitor. In the Editor, create a project with a mode that has three image elements (background layer) on keys: F5 = a normal image, F6 = the 8000x6000 image, F7 = the corrupt file. Save it. Build the Controller (`build\Ares\Controller\Ares.Controller.exe`) and the command-line player (Debug, `bin\Debug`) from this commit.

1. Close the Editor. Start the Controller; it starts the command-line player. Open Settings > Images: "Show images on a second screen" is unticked, the screen list shows only the second monitor (e.g. "DISPLAY2 (1920 x 1080)"), never the primary one, and no note is shown.
2. Tick the box, choose the second monitor, OK. A black full-screen window appears on the second monitor only. The Controller keeps the keyboard focus (keys still trigger elements), and the window has no taskbar button and no Alt+Tab entry.
3. Open the project in the Controller, press F5: the image fills the second monitor. Press F6: the large image appears within a few seconds, sharp, and the Controller stays responsive. Press F7: the Controller's messages window shows an error for the corrupt file, and the player keeps running (F5 still works afterwards).
4. Settings > Images, untick the box, OK: the window on the second monitor disappears. Tick it again, OK: it comes back with the last image.
5. Unplug the second monitor (or switch it off so Windows removes it): the window disappears, the primary monitor shows nothing. Open Settings > Images: the list is empty, the box and the list are disabled, and the note says no second screen is attached; OK keeps the player's choice. Plug it back in: the image comes back on it without any action.
6. Close the Controller (it stops the player), start it again: images show on the second monitor again without opening Settings.
7. The player owns the choice (`5d9927d`): untick "Show images", OK, close the Controller and start it again: no image window appears, and Settings > Images shows the box unticked and the same monitor. Tick it again, OK. The Controller never changes the screen on its own when it connects.
7a. Settings > Images, change the screen or the box, then Cancel: nothing changes on the screens. Open Settings again, change only something on another tab (e.g. Display), OK: the image screen doesn't change.
7b. With three monitors (if available): choose monitor 3, OK, unplug monitor 3; open Settings, change only another tab, OK: the player does not switch to monitor 2. Plug monitor 3 back in: images return there.
7b2. With the Editor open the whole time: in the Controller untick "Show images", OK, close the Editor, then close and restart the Controller: images stay off (the Editor didn't write the old choice back). Same with the WinForms Player connected instead.
7c. While the Controller runs, close the command-line player (or end it in the Task Manager) and start it again: the Controller reconnects and images show on the chosen monitor again.
8. Switch the Controller to German (restart): the tab is called "Bilder", the checkbox "Bilder auf einem zweiten Bildschirm anzeigen", the label "Bildschirm:", and both notes are German.
9. If available: set the second monitor to 150 % scaling in Windows: the image still covers the whole monitor, without a border or blur at the edges.

## IMG3: compatibility of Controller and player versions (`c39e3f9`, `11ae462`, `a7b1fbf`)

1. New Controller with an Ares 3.4.2 command-line player (installed version): connecting works as before, music and modes work, Settings > Images shows the note that the player can't show images, and the box and list are disabled. The player's log/messages show no errors about unknown commands.
2. Ares 3.4.2 Controller with the new command-line player: connecting, modes, music, volume and tags work as before, no errors in either messages window, and no image window appears unless image display was enabled before (then the background shows on the stored screen).
3. Web controller (browser on the player's port) with the new player: the page works as before (modes, music, volume).
4. New Controller with the 3.4.2 player: Play > Hide Images and the "Hide Images" button do nothing, and neither side shows an error.

## IMG5: overlays, Stop All and Hide images (`6d04891`, `aec0d6c`, `e6888fe`, `786fe63`)

Setup as in IMG2 (second monitor, images shown). In the Editor, add to the mode: F8 = an overlay "map" (layer Overlay, e.g. a PNG with transparency, maximum size 50 %), F9 = an overlay "letter", F10 = a background "tavern" with "Hide overlays" ticked, F11 = a background "forest" without it. Save, then open the project in the Controller.

1. In the Editor's trigger/mode view, F8 and F9 are labelled as endless (like a looped sound); F10 and F11 aren't.
2. Press F11, then F8: the map appears centred over the forest, at most half the screen wide and high, transparent parts show the forest. The Controller shows F8 as active. Press F9: the letter appears on top of the map.
3. Press F8 again: the map disappears, the letter stays, F8 is no longer active.
4. Press F8 again, then Stop All (button or Escape): both overlays stay, F8 and F9 stay active. Press F8: the map disappears.
5. Press F10: the tavern replaces the forest, the letter disappears and F9 is no longer active. Press F9, then F11: the letter stays over the forest.
6. Start some music (a music element of the project), then press "Hide Images" in the Controller: the screen turns black, all overlays disappear, F9 is no longer active, and the music keeps playing. Press F11 and F8, then use Play > Hide Images: the same happens.
7. Web controller (browser on the player's port, Controller still connected): trigger F11 and F8 on the page, then press the page's "Hide images" button: the screen turns black, and F8 is no longer active on the page and in the Controller. With the page in German, the button reads "Bilder ausblenden".
8. Press F8, then change a fundamental player setting (e.g. the music directory, via the Controller's settings or the player's settings file + restart): the overlay disappears (full stop).
9. German Controller: the button and the menu item read "Bilder ausblenden".

## IMG6: overlay mixed with audio (`aec0d6c`, `e6888fe`, `786fe63`)

In the Editor, add F12 = a parallel container with an overlay "map", a looped sound and a music list whose first title has a start delay of 20 s; and a music list element "Tavern music" with a trigger that stops music.

1. Press F12: the map appears and the sound loops; no music yet.
2. Within 20 s press Stop All: the sound stops, the map stays, F12 stays active, and after the 20 s no music starts.
3. Trigger "Tavern music": it starts (it must not be skipped because of F12).
4. Press F12: the map disappears and F12 is no longer active. Press F12 twice more: it starts and stops again normally.
5. Press F12 (the sound loops, the map shows), then "Hide Images": the map disappears and the whole element stops, its looped sound included (by design: Hide images stops the elements whose overlays it removes). Music started by another element keeps playing.

## IMG7: idle image of the project (`6218d20` playback, and the commit "Image display: idle image in the Editor")

Setup as in IMG5 (second monitor, images shown, project with F8 and F11). Put an image `start.png` in the images directory and one image outside it.

1. In the Editor, open the saved project and right-click the project node: below "Sort Modes" are "Set Idle Image..." and "Remove Idle Image"; the latter is disabled. With the project node selected, the main Edit menu shows both items too, "Remove Idle Image" disabled. In German: "Ruhebild festlegen..." and "Ruhebild entfernen".
2. "Set Idle Image...", choose the image outside the images directory: an error message names the images directory, nothing changes ("Remove Idle Image" stays disabled, the project isn't marked as changed).
3. "Set Idle Image...", choose `start.png`: the project is marked as changed, "Remove Idle Image" is now enabled (context menu and Edit menu). Undo: disabled again and the project is no longer marked as changed. Redo. "Set Idle Image..." with `start.png` again: no new undo step (one Undo removes the idle image). Redo, save.
3a. "Remove Idle Image": disabled afterwards, project changed. Undo: enabled again, project unchanged.
4. Open the project in the Controller: `start.png` appears on the second monitor at once, whole image visible (black bars where the aspect ratio differs).
5. Press F11, then F8, then "Hide Images": the forest and the map disappear and `start.png` shows again.
6. Press F8, then open another project (or the same one again) in the Controller: the map disappears, F8 is no longer active, and the new project's idle image (or a black screen if it has none) shows.
7. In the Editor, "Remove Idle Image", save, reopen in the Controller: the screen is black.

## IMG8: images in packages (commit "Image display: images in packages")

Use the IMG7 project with `start.png` as idle image and images in a subfolder (e.g. `maps\tavern.jpg`).

1. In the Editor, export the project (File > Export) to a `.apkg`. Open it with a zip tool: besides the project file and the `Music`/`Sounds` entries it has `Images/start.png` and `Images/maps/tavern.jpg`, each once, even if several elements use the same image.
2. Point the images directory (settings) to an empty folder, import the package: the images land in that folder (`start.png`, `maps\tavern.jpg`), and the Error window shows no image errors for the imported project.
3. Import again into the same folder: the usual "overwrite?" question appears for the existing images too.
4. Export only some elements (right-click an image element > Export): the package contains its image.
5. If available, import the package with Ares 3.4.x: it is refused as an invalid import file, and nothing is written.
6. Add a file `Images/notes.txt` to the package with a zip tool, import it: it is refused as an invalid import file, and nothing is written.

## IMG9: File Explorers unchanged after an internal refactor (commit "Editor: file type decisions in one place")

No visible change is intended; check that music and sounds still behave as before.

1. Open the Music and the Sounds File Explorer: both show their directory with the usual files (music also shows playlists `.m3u`/`.pls`), and the window titles read "Music"/"Sounds".
2. Drag a music file and a sound file into a mode: a music element and a sound element are created; play both from the File Explorer and from the project.
3. Music explorer: the tag editing menu item is there; filters "used in project"/"unused" work in both explorers.
4. Copy a file in the File Explorer (Ctrl+C) and paste it into another folder of the same explorer; open a file in the external editor (if configured).
5. Re-run the steps of the open F1 and F7 sections.

## IMG10: Image File Explorer (commit "Image display: Image File Explorer")

Images directory with a few images in the root and in a subfolder `maps`, plus a `.txt` file.

1. View menu: "Image File Explorer" (German "Bilder Explorer") is listed below the Sound File Explorer, with the image icon. It opens a docked window "Images Explorer" ("Bilder-Explorer") showing the folder tree with the images (folder and image icons); the `.txt` file is not listed.
2. Close the window, open the View menu: the item is unchecked; choose it: the window comes back. Close and restart the Editor with the window open: it is restored at the same place.
3. Copy a new image into the images directory, press "Refresh" ("Aktualisieren"): it appears. Change the images directory in the settings: the tree shows the new directory at once.
4. Drag an image into a sequential, parallel or choice container editor (and into a mode element's container): an image element titled like the file is created, layer Background; it shows the image when played.
5. Drag the `maps` folder into a container: one image element per image in the folder (and subfolders).
6. Drag an image onto a music list, a random music list and a sound choice of a background sounds element: the cursor shows "not allowed" and nothing is added. Dragging music/sound files there still works as before.
6a. Set the images directory to a path ending with `\` (or a drive root such as a USB stick `E:\`), drag the `maps` folder into a container: the created elements show the paths `maps\...` (not `aps\...`) and their images play.
7. Drag an image into the Music or Sound File Explorer: not allowed; the file isn't copied or moved.
8. The Image File Explorer has no context menu, no delete/rename, and dropping files onto it does nothing.

## IMG11: Editor image preview and thumbnail (commit "Image display: Editor preview and thumbnail")

A project with a background image element, an overlay image element and a sequential container [overlay, sound].

1. View menu: "Image Preview" ("Bildvorschau") is listed below the Image File Explorer. It opens a docked window with a black area and a "Hide All Images" ("Alle Bilder ausblenden") button.
2. Play the background element in the Editor: the preview shows it, as on the player's screen (fit mode respected). Play the overlay element: it appears on top, at its maximum size.
3. "Hide All Images": the preview turns black (or shows the project's idle image, if one is set), and the overlay element (and the sequence holding an overlay) stops playing.
4. Close the preview, play an image, reopen it from the View menu: it shows the current images at once. Restart the Editor with the preview open: it is restored at the same place.
4a. With the preview closed, play an image element whose file is broken (e.g. a `.txt` renamed to `.jpg`): no error box from the preview. With the preview open: one error box, even if several such images are played quickly.
5. Float the preview window, dock it again, play an image each time: it keeps updating.
6. Open an image element's editor: below the options, a thumbnail of the image is shown, fitted, on black. Choose another file with "...": the thumbnail changes. Undo: the old thumbnail comes back. An element without a file, or with a missing file: black, no error message.
7. Close the Editor with images shown in the preview: no error.

## IMG12: images in the WinForms Player (commit "Image display: WinForms Player")

Two monitors; the WinForms Player (`Ares.Player.exe`), not the command-line player. A project with a background and an overlay image element.

1. Settings: a page "Images" ("Bilder") shows a check box "Show images on screen:" ("Bilder zeigen auf Bildschirm:") and a list with the second monitor (name and size). The primary monitor is not listed. Choose the second monitor, check the box, OK.
2. Play the background element: it fills the second monitor. Play the overlay: it appears on top. The toolbar has a "Hide All Images" ("Alle Bilder ausblenden") button next to Stop: it removes the images (idle image if set) and stops the overlay element.
3. Drag the Player window onto the second monitor: the images disappear from it. Drag it back: they reappear. Minimize the Player while it is on the second monitor: the images come back.
4. Reopen the settings while the Player window is on the second monitor: the second monitor isn't offered, the choice is kept; OK keeps showing nothing there until the window leaves.
5. Connect the Java Controller to the WinForms Player: its screen choice lists the monitors (the one with the Player window not selectable), choosing one shows the images there, and "Hide Images" works. Unplugging/plugging a monitor updates the Controller's list.
6. Close and restart the Player: the chosen screen and the check box are restored.
7. The command-line player still shows images as before (IMG2 steps 1–3; its image code moved to a shared class).

## IMG13: image paths must lie inside the images directory (`a3d151a`)

A project file edited by hand (text editor): one image element with `..\outside.jpg` as file, one with an absolute path such as `C:\Windows\Web\Wallpaper\Windows\img0.jpg`, and the project's idle image set to an absolute path.

1. Open the project in the Editor: the error window lists both elements and the project with "Image path ... does not lie inside the images directory" ("Bildpfad ... liegt nicht im Bilderverzeichnis"). The elements' thumbnails stay black.
2. Play the project in a player with image display switched on: no idle image; playing either element shows nothing and reports "Invalid image path (must lie inside the images directory): ..." ("Ungültiger Bildpfad (muss im Bilderverzeichnis liegen): ..."). A sequence holding such an element continues with its next element.

## IMG14: overlays don't block where no images are shown (`7d25c74`)

A project with a sequential container [overlay image, sound effect], on a key.

1. Command-line player (via the Controller) with "Show images" unticked: press the key: the sound plays right away, the sequence finishes by itself, no error. Tick "Show images", OK, press the key again: the overlay appears and the sound only plays after the overlay is stopped (or Hide Images). Press the key again and, while the overlay is shown, untick "Show images", OK: the overlay element stops and the sound plays.
2. Same with the WinForms Player and its "Show images on screen" check box.
3. Editor: play the sequence with the Image Preview closed: it waits at the overlay (the overlay element stays active) until it is stopped; same with the preview open.

## IMG15: images directory next to music and sounds (`f7bfd44`)

1. Editor, Settings: the General tab shows a third row "Image Files:" ("Bilddateien:") below "Sound Files:", with the current images directory and a "..." button, aligned like the two rows above. The boxes below (settings storage, options) are complete, nothing is cut off or overlapping, in English and in German. There is no "Images" tab any more.
2. Choose another folder with "...", OK: the Image File Explorer shows the new folder at once. Reopen the settings: the new folder is shown. Cancel after changing it: nothing changes.
3. Resize the dialog: the row widens and the "..." button stays at the right edge like the others; the dialog can't be made smaller than its content.
4. WinForms Player, Settings: the same row on the General tab; the "Images" tab only has "Show images on screen:" and the screen list. Change the images directory, OK: images play from the new folder.
5. If you use high DPI scaling (e.g. 150 %): the new row lines up with the others.

## IMG16: Image File Explorer icons and preview (commit "Image display: Image File Explorer preview and icons")

Images directory with a few images in the root and in a subfolder, plus one corrupt file (a renamed `.txt` as `.jpg`).

1. Open the Image File Explorer (View menu): its tab (and the window when floated) shows a picture icon, like the music and sound explorers show theirs. The toolbar has the same refresh icon as the other explorers, with the tooltip "Refresh" ("Aktualisieren").
2. Below the tree there is a black preview area of about 150 pixels. Select an image: it appears in the preview, fitted, on black. Select another one: the preview changes. Select a folder: black.
3. Select the corrupt file: black, no error message.
4. Drag the splitter: tree and preview resize; making the window taller keeps the preview's height. Restart the Editor with the explorer open: the preview is there again.
5. Change the images directory in the settings, OK: the tree shows the new folder and the preview is black. Refresh: the preview is black again until an image is selected.
6. Dragging images and folders into containers still works as before (IMG10).
7. In a folder with many large photos, hold the down arrow key in the tree: the preview waits until the selection rests (about 0.2 s), then shows the selected image; the Editor stays responsive and its memory (Task Manager) doesn't climb by hundreds of MB.
