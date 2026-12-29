# Image display

The players show images on a second monitor as an additional effect during a session, like music and sounds. It is simple image display only: no battle maps, no lighting, no video. Implemented on branch `feature/image-display` (Ares 4, December 2026); a port of the WinForms version for Ares 3.4.

## Concepts

- **Background layer.** One full-screen mood image at a time. The "empty" state is the project's idle image; without one the screen is black (the window stays open).
- **Overlay layer.** Handouts or character images drawn on top of the background. Several overlays can be shown at once.
- **Idle image.** A per-project image (always shown with fit mode *Fit*), shown when the project is loaded and whenever the user hides all images.

## Behaviour

| Action | Background | Overlays |
|---|---|---|
| Project loaded | idle image | none |
| Background element triggered | replaced | the overlays' elements are stopped if the element's *Hide overlays* flag is set (default: on); never its own element's overlays |
| Overlay element triggered | unchanged | added; stays until stopped (skipped where images aren't shown, see below) |
| Overlay element stopped (toggled off) | unchanged | that overlay removed |
| **Hide All Images** | idle image | all removed; their elements are stopped, audio included |
| **Stop All** (button, Escape, web controller) | unchanged | unchanged; all audio and pending steps stop, elements showing an overlay stay active |
| Internal full stop (open/reload project, Editor play/stop) | unchanged | removed |
| Image display switched off (settings, web API) | unchanged | removed; their elements are stopped |

- Backgrounds are **instantaneous**: set and done, never "playing".
- Overlays behave like **looping audio** where images are shown: their elements run until stopped, so the Player and the web controller show them as active and can toggle them off.
- An overlay inside a sequential container blocks it, like a looping sound, but only where images are shown (`PlayingModule.SetImagesShown`): in the command line player, or with the display switched off or no screen chosen, an overlay is skipped like a failed image (no error), so sequences go on. The setting counts, not whether the chosen monitor is attached right now. Switching the display off removes the overlays and stops their elements, so no sequence stays blocked invisibly. The Editor always blocks, preview open or not.

## Model (`Ares.Data`)

- Element type `IImageEffect` (`ImageEffect.cs`, visitor `VisitImageEffect`): image file relative to the images directory; layer (background, overlay); fit mode (fit with black bars, fill with cropping, stretch); overlay only: maximum size in percent of the screen's width **and** height (default 80 %; the overlay fits into a box of p % × p % and keeps its aspect ratio); background only: *Hide overlays* (default on).
- `IProject.IdleImageFilePath`, XML attribute `IdleImage` on the project, written only when set.
- Images are allowed in sequential, parallel and choice containers and as mode elements, not in music lists, background sounds or macros (`ImageFiles.ContainerAcceptsImages`, `ImageFiles.MayAddToContainer`; music lists would stall at an image).
- Compatibility: Ares 4.1 and older drop image elements when they save a project and refuse packages with images.

## Files

- **Images directory** (`ImagesDirectory`, `<Directories Images=...>`), stored and synced between Editor and Player like the music and sounds directories (part of the fundamental settings change); General settings page, third row. Default `Pictures/Ares` (a folder of its own: package imports may overwrite files of the same name).
- **Paths must lie inside the images directory** (elements and idle image): `ImagePaths.TryResolve` refuses empty, rooted, invalid and `..`-escaping paths and normalizes `\`; players report such an element and go on as with a failed image.
- Model checks: image element without a file, path outside the images directory, missing image file, missing idle image.
- Package export/import carries the images under `Images/`; entries that aren't image files are refused on import, images outside the images directory are left out of the export.
- Formats: JPG, PNG, BMP, GIF (first frame), WebP, decoded with SkiaSharp (`ImageLoader`, EXIF rotation applied).

## Display (`Ares.Playing`, `Ares.CommonGUI`)

- `ImageComposition` holds the state (background, overlays in order, idle image); `ImagePlayer` owns it and notifies an `IImageDisplay`, which pulls `PlayingModule.GetImageComposition()` later (pull model). `Ares.Playing` knows no UI toolkit.
- `ImageLayout` (placement: overlays side by side in the order they appeared, centred, each limited to its maximum size), `ScreenSelection` (screen choice, preview shape, decode limit), `ImageCompositionView` (draws a composition at any size), `ImageDisplayFanOut` (moves notifications to the UI thread, decodes on a worker one at a time, keeps the old picture until the new one is decoded, disposes replaced bitmaps on the UI thread), `ImageScreenHost` + `ImageScreenWindow` (the borderless full-screen window), `ImageDisplay` (the player's choice), `ImageThumbnail` (Editor previews).
- Decoding: images are scaled down to the largest screen that may show them. Corrupt or unsupported files are reported (messages window, web controller) and drawn as nothing.
- **Lock rules**: L1 another player's `Stop()` only with no lock held; L2 lock order `StartElementPlayer.syncObject` → `ImagePlayer`'s lock, `ImagePlayer` never calls out under its lock except L3; L3 `IImageDisplay.CompositionChanged()` only posts; L4 an overlay is registered under the element player's lock after checking that it wasn't stopped.
- **Screens**: a screen id is `name|x,y,wxh`; a stored id matches exactly, else by a unique name with the same size (monitors rearranged). The primary screen is never used, nor the screen with the Player's window (unless it is minimized or in the tray). If the chosen screen isn't attached, nothing is shown: the images never cover the user's own screen.

## Players

- **GUI Player** (Avalonia): settings page "Images" (enable, screen), "Hide All Images" in the toolbar and the Play menu. The Player owns the screen choice and stores it in its settings (the Editor's settings sync doesn't override it).
- **Command line player**: no display (`images.available: false`), overlays skipped.

## Editor

- Image elements: "Add Image" in the Project Explorer (modes, sequential/parallel/choice containers), editor with file (dragged from the Image File Explorer; the title follows the file while it is still automatic), layer, fit mode, maximum size, *Hide overlays*, and a preview shaped like the image screen.
- **Image File Explorer** (View menu, read-only, `ImageExplorer`): tree of the images folder with a preview of the selected file; images and folders dragged into containers create image elements; the Music and Sounds Explorers refuse them.
- **Image Preview** (View menu, `ImagePreviewWindow`): shows what the image screen would show while elements are played, with "Hide All Images"; it is the playback's image display only while it is visible. Both windows are created on demand or for a saved layout that has them.
- Project node: "Set Idle Image..." / "Remove Idle Image". Undo actions for all changes.

## Web API and web controller

- State part `images` (`available`, `enabled`, `screen`, `screens` with `selectable`/`selected`), SSE event `images`; `PUT /api/images/display` and `POST /api/images/hide` (see `WebApi.md`).
- Web controller (also the Foundry tab): card "Images" on the Player page with "Hide all images", "Show images" and the screen choice.

## Not built

Fades/crossfades, fixed overlay positions, video, tags for images, a mirror of the image screen in the Player, Editor output on the real second monitor.
