# Image display

Status: implemented on branch `feature/image-display` (based on `master`, independent of `feature/light-effects`), 2026-12-22. Not yet verified manually in full: see the `IMG<n>` sections in `bugs/MANUAL_TESTS.md`. Planned for release 3.5.0.

## Goal

The players show images on a second monitor as an additional effect during a session, like music, sounds and light effects. It is simple image display only: no battle maps, no lighting, no video.

## Concepts

- **Background layer.** One full-screen mood image at a time. The "empty" state is the project's idle image; without an idle image the screen is black (the window stays open).
- **Overlay layer.** Handouts or character images drawn on top of the background. Several overlays can be shown at once.
- **Idle image.** A per-project image (file only, always shown with fit mode *Fit*), shown when the project is loaded and whenever the user presses **Hide all**.

## Behaviour

| Action | Background | Overlays |
|---|---|---|
| Project loaded | idle image | none |
| Background element triggered | replaced | the overlays' elements are stopped if the element's *Hide overlays* flag is set (default: on); never its own element's overlays |
| Overlay element triggered | unchanged | added; stays until stopped (skipped where images aren't shown, see below) |
| Overlay element stopped (toggled off) | unchanged | that overlay removed |
| **Hide all** | idle image | all removed; their elements are stopped, audio included |
| **Stop All** (button, Escape, controllers) | unchanged | unchanged; all audio and pending steps stop, elements showing an overlay stay active |
| Internal full stop (open/reload project, settings dialog, Editor play/stop) | unchanged | removed |
| Image display switched off (player settings, Controller) | unchanged | removed; their elements are stopped |

- Backgrounds are **instantaneous**, like light effects: set and done, never "playing".
- Overlays behave like **looping audio** (where images are shown): their elements run until stopped, so the Player and Controllers show them as active and can toggle them off.
- An overlay inside a sequential container blocks it, exactly like a looping sound. Only where images are shown, though (`PlayingModule.SetImagesShown`): on players without a display (Mono/Android, other hosts) or with the display switched off in the settings, an overlay is skipped like a failed image (no error), so sequences go on. The switch counts, not whether the chosen monitor is attached right now (so with the box ticked on a single-monitor PC, overlays block although nothing is visible). Switching the display off removes shown overlays and stops their elements, so no sequence stays blocked invisibly. With images not shown, an overlay with an invalid path isn't reported (the model checks still flag it). The Editor always blocks, preview open or not.

## Model (`Ares.Data`)

- One element type `IImageEffect` (`ImageEffect.cs`):
  - image file, relative to the images directory
  - layer: background or overlay
  - fit mode: fit (black bars), fill (crop), stretch
  - overlay only: maximum size in percent of the screen's width **and** height, default 80 %. The overlay fits into a box of p % × p % of the screen and keeps its aspect ratio (1920×1080 at 50 %: box 960×540, a 3:2 map becomes 810×540).
  - background only: *Hide overlays* flag, default on
- `IProject.IdleImageFilePath`, XML attribute `IdleImage` on the project, written only when set.
- Compatibility: Ares 3.4.2 and older drop image elements when they save a project and may fail on image elements inside containers. Packages with images (`Images/...` entries) are refused as invalid by Ares 3.4.x.

## Files

- **Images directory** in the settings (`ImagesDirectory`), set on the general settings page below the music and sounds directories, in Editor and players (the row is added in code by `SettingsDialog`, whose layout is localized in its resx files). Default: `Pictures\Ares`, a folder of its own, because package imports may overwrite files of the same name. The command-line player needs a restart after it changes.
- **Paths must lie inside the images directory** (element images and idle image). `Ares.Data/ImagePaths.TryResolve` refuses empty, rooted, invalid and `..`-escaping paths; players report such an element as an error and continue as with a failed image, the Editor's thumbnail shows nothing.
- Model checks (`Ares.ModelChecks`): image element without a file, path outside the images directory, missing image file, missing idle image. `ImageFiles.cs` holds the extensions and the "inside the images directory" check for the Editor's file selection.
- Package export/import carries the images under `Images/`; entries that are not image files are refused on import, images outside the images directory are left out of the export.
- Formats: whatever GDI+ on .NET Framework reads (JPG, PNG, BMP, GIF), EXIF rotation applied. No WebP/AVIF.

## Display

- `Ares.Playing/ImageComposition.cs`: pure composition state (background, overlays in order, idle image). `ImagePlayer.cs` owns it and notifies an `IImageDisplay`; the display pulls `PlayingModule.GetImageComposition()` (pull model). `Ares.Playing` stays free of WinForms.
- `Ares.CommonGUI`: `ImageLayout` (pure placement), `ScreenSelection` (pure screen choice), `ImageCompositionView` (draws a composition at any size), `ImageDisplayFanOut` (moves notifications to a UI thread, decodes off it, keeps the old picture until the new one is decoded, disposes replaced bitmaps), `ImageScreenHost` (the full-screen window on its own STA thread), `ImageDisplay` (a player's screen choice, stored in its settings), `ImageThumbnail` (Editor).
- Overlay layout is automatic: overlays sit side by side in the order they appeared, share the width, stay centred, each limited to its maximum size.
- Decoding: images are scaled down to the largest screen that may show them, but only as far as they still cover it. An image being decoded is not decoded again when the composition changes meanwhile. Known limit: the cache is keyed by path, so after switching to a larger monitor an image stays at the smaller decode until it leaves the screen.
- Robustness: corrupt or unsupported files are reported (messages window, Controller) and drawn as nothing; drawing errors never end the window.

### Lock rules

- **L1** Another player's `Stop()` is called only with no lock held.
- **L2** Lock order `StartElementPlayer.syncObject` → `ImagePlayer` lock; `ImagePlayer` never calls out under its lock, except L3.
- **L3** `IImageDisplay.CompositionChanged()` only posts (`BeginInvoke`); the GUI pulls the snapshot later. Never report errors or call the display while holding `ImagePlayer`'s lock.
- **L4** An overlay is registered under the element player's own lock after checking that it wasn't stopped.

### Screen selection

- The window is borderless, top-most, not in the taskbar and never activated. The screen is stored by device name, not by index.
- The primary screen is never used. The WinForms Player also excludes the screen showing its own window (not while it is minimized or hidden in the tray). If the configured screen is not attached, nothing is shown: the images never cover the user's own screen.

## Players

- **Command-line player** (the one the Java Windows Controller starts): the screen is chosen in the Controller; the player stores the choice in its settings.
- **WinForms Player**: settings page "Images" (enable, screen), **Hide All Images** toolbar button; the Controller can choose the screen too.
- Mono/Android players: project files updated, unverified; no display (see Behaviour).
- Not built: a mirror of the second screen in the Player's main window.

## Editor

- Image File Explorer (View menu, read-only): dragging images or folders into containers creates image elements. Music lists, background sound choices and macros refuse images.
- Image element editor: file picker (only inside the images directory), thumbnail, layer, fit mode, layer-specific options.
- Project menu: *Set Idle Image...* / *Remove Idle Image*.
- Dockable **Image Preview** (View menu) showing what the screen would show while elements are played, with **Hide All Images**. Not built: output on the real second monitor.
- Settings: the images directory on the general page; no images page.
- Undo actions, icons, strings in English and German.

## Remote control

Image elements appear to Controllers like any other element. The TCP protocol version stays 4 (the Java Controller rejects any other). Neither side can skip an unknown command that carries data, so commands with data are sent only after the other side announced support.

Controller → player:

| Byte | Data | Meaning | Older player |
|---|---|---|---|
| 17 | none | "I can do images, send screens" | ignored, safe |
| 18 | Int32 enabled (0/1), string device name (≤ 256 bytes; "" or unattached = none) | set image display | sent only after a 21 arrived |
| 19 | none | Hide images | sent only after a 21 arrived |

Player → controller, message 21, only on a connection that sent 17, whole list in **one** write:
- `21 0 e` start (e = enabled), `21 1 f` + Int32 width + Int32 height + string device name per screen (f: 1 selected, 2 primary, 4 selectable), `21 2 0` end.
- Sent in answer to 17, after applying 18, and when the attached screens change.
- Strings: 2-byte big-endian length + UTF-8; ints big-endian. Golden byte vectors shared by the C# and Java tests: `Ares.Tests/Players/ImageScreenProtocol.golden.txt`.
- The Java Windows Controller has a screen menu, a Hide images menu item and button; the player owns the screen choice (stored in its settings), the Controller only shows it and sends a change when the user changes the Images settings. The players commit such a change to the settings shared with a running Editor. The web controller has a Hide images button. Android controller and MeisterGeister plugin: not done.

## Not built

Fades/crossfades, fixed overlay positions, video, tags for images, the Player's mirror, Editor output on the real second monitor.

## Merging with light effects

Both features edit the same lists (`IElementVisitor` and its implementers, `ElementFactory`, `IElementPlayerClient`, `ProjectExplorer` menus, string resources). The conflicts are mechanical: keep both entries.
