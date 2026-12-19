# Image display

Status: design agreed 2026-12-19, not implemented. Branch: `feature/image-display` (based on `master`, independent of `feature/light-effects`).

## Goal

The Player shows images on a second monitor as an additional effect during a session, like music, sounds and light effects. It is simple image display only: no battle maps, no lighting, no video.

## Concepts

- **Background layer.** One full-screen mood image at a time. The screen is never black: the "empty" state is the project's idle image.
- **Overlay layer.** Handouts or character images drawn on top of the background. Several overlays can be shown at once.
- **Idle image.** A per-project image, shown when the project is loaded and whenever the user presses **Hide all**.

## Behaviour

| Action | Background | Overlays |
|---|---|---|
| Project loaded | idle image | none |
| Background element triggered | replaced | stopped if the element's *Hide overlays* flag is set (default: on) |
| Overlay element triggered | unchanged | added; stays until stopped |
| Overlay element stopped (toggled off) | unchanged | that overlay removed |
| **Hide all** | idle image | all stopped |
| **Stop All** (audio) | unchanged | unchanged |

- Backgrounds are **instantaneous**, like light effects: set and done, never "playing".
- Overlays behave like **looping audio**: they are running elements until stopped, so the Player and Controllers can show them as active and toggle them off.
- Stop All must explicitly skip overlay elements. It never changes the screen.
- An overlay inside a sequential container blocks it, exactly like a looping sound.

## Model (`Ares.Data`)

- One new element type, an image element (working name `IImageEffect`), not two types:
  - image file, relative to the images directory
  - layer: background or overlay
  - fit mode: fit (black bars), fill (crop), stretch
  - overlay only: maximum size in percent of the screen's width **and** height, default 80 %. The overlay fits into a box of p % × p % of the screen and keeps its aspect ratio; whichever side hits its limit first decides (1920×1080 at 50 %: box 960×540, a 3:2 map becomes 810×540).
  - background only: *Hide overlays* flag, default on
- Usual new-element work, following the light-effects pattern: interface, implementation, `ElementFactory` (create + XML), `IElementVisitor.VisitImageEffect` and every implementer (`FileElementSearcher`, `FileLists`, `FileSearch`, `FileChecks`, `ReferenceChecks`, player visitors), a new `IElementPlayerClient` method; `MusicPlayer`/`MacroPlayer` reject the element.
- **Idle image** is a project-level setting (file + fit mode), not an element. The file machinery walks elements only, so `FileLists`, `FileChecks` and package export (`.apkg`) need explicit additions for it, each with a test.
- Project XML gains new data. Check that older Ares versions ignore it instead of failing.

## Files

- New **images directory** in the settings, equivalent to the music and sounds directories, in both Editor and Player.
- Model checks report missing image files, like missing sounds.
- Package export/import includes image files. The zip-slip and crafted-path concerns from the editor review apply.
- Formats: whatever GDI+ on .NET Framework reads (JPG, PNG, BMP, GIF). No WebP/AVIF.

## Display

- Composition logic (current background, active overlays in order, layout rectangles) is plain, non-GUI code, built test-first.
- Overlay layout is automatic: overlays sit side by side in the order they appeared, share the width, stay centred, each limited to its maximum size. Removing one re-arranges the rest.
- One drawing control renders a composition at any size. It is used for the full-screen window and for the mirrors. It lives in a shared assembly used by Player and Editor (`Ares.CommonGUI`).
- `Ares.Playing` stays free of WinForms: playback calls an interface, the GUI implements it. Playback threads marshal to the UI thread.
- Robustness (a Player crash interrupts a game): decode images off the UI thread, catch corrupt or unsupported files and log them, dispose replaced bitmaps.
- Decoding: large images are scaled down to the size of the display screen, but only as far as they still cover it, so a Fill background is never enlarged again. An image already being decoded is not decoded a second time when the composition changes meanwhile.

## Player

- Borderless full-screen window on the configured monitor. Store the screen's device name, not its index. If that monitor is not attached, show nothing: never cover the user's own screen.
- **Mirror** of the second screen in the main window.
- **Hide all** button next to the mirror.
- Settings page: enable, monitor, images directory.

## Editor

- Images tab in the file explorer next to Music and Sounds; dragging an image into the project creates an element. Folder moves by drag & drop stay disabled (F1).
- Element editor: file picker, thumbnail, layer, fit mode, layer-specific options.
- Idle image setting on the project (project properties or the project node's context menu).
- Dockable **screen preview** panel (the mirror) showing element previews; optionally also on the real second monitor.
- Undo actions, icons, strings in English and German.

## Remote control

- Image elements appear to Controllers like any other element, so triggering them needs no protocol change.
- **Hide all** is a new command: Player web server/web controller and the TCP controller protocol first. Older controllers that don't know it keep working.
- Java Controller (needs JDK + ant), Android controller and the MeisterGeister plugin: later.

## Not in step 1

Fades/crossfades, fixed overlay positions, video, Mono/Android players (they ignore image elements), tags for images.

## Step-1 plan

1. Model: image element, idle image, XML, visitors, file checks, package export.
2. Composition and layout logic, drawing control.
3. Player: window, mirror, Hide all, overlays as running elements, Stop All exemption, settings.
4. Editor: images directory, explorer tab, element editor, idle image setting, preview panel.
5. Remote: Hide all in the web controller and the TCP protocol.

## To verify before implementing

- Whether Controllers already show active elements (assumed: then overlays show as active and can be toggled off with no protocol change).
- How Stop All stops element players in `PlayingModule`, and where the overlay exemption goes.
- Whether element types are stored as numbers anywhere (XML, controller protocol). `feature/light-effects` adds a type too; both branches must not pick the same value.
- How older Ares versions react to unknown project XML.

## Merging with light effects

Both features edit the same lists (`IElementVisitor` and its implementers, `ElementFactory`, `IElementPlayerClient`, `ProjectExplorer` menus, string resources). The conflicts are mechanical: keep both entries.
