# Manual tests: image display (Ares 4 port)

Open checks only; a section is deleted when it passed. Fork-only file (whether it goes into a PR is decided later).

## IMG1: Image window on the chosen screen (step 18, "Image display: image window and its host")

GUI Player (since step 22). Windows with two monitors; Linux/X11 if available.

1. Choose the second monitor for the images, start an element with a background image: a borderless black window covers the whole second monitor (no taskbar button, no gap at the edges, also with display scaling 125 % / 150 % and with different scaling on the two monitors), the Player keeps the focus.
2. Fit/Fill/Stretch and overlays look like the Editor's preview (black bars, overlays in the bottom row).
3. Click into the image window and press Alt+F4: the window stays.
4. Switch the screen in the settings or the web controller: the window moves to the new monitor and is full screen there.
5. Switch the image display off: the window disappears; on again: it comes back with the current image.
6. Unplug (or disable in the Windows display settings) the image monitor: the window disappears, no error; plug it in again: the images come back on it.
7. Note what Windows reports as the screen name (shown in the screen choice): friendly name or `\\.\DISPLAYn`.
8. Close the Player: the image window closes with it, the process ends.

## IMG2: Images folder on the General page (step 20, "Image display: images folder in the settings dialog")

Editor or Player, Settings, page General.

1. The folder group shows a third row "Image Files:" ("Bilddateien:" in German) with the images folder (default `Pictures\Ares`), aligned with the music and sound rows; a long path is shortened at the front.
2. "..." opens the folder picker at the current images folder (if it exists); choosing another folder shows it in the row; OK, reopen the dialog: the new folder is shown. Cancel keeps the old one.

## IMG3: Images page of the Player's settings (step 21, "Image display: images page of the Player's settings")

Player (since step 22), Settings, page "Images" ("Bilder").

1. With two monitors: "Show images on:" with a list that offers only the second monitor as "name (width x height)"; the primary monitor is not offered. Check box and list sit on one line.
2. Move the Player window onto the second monitor and open the settings: that monitor isn't offered, the hint "No screen available: ..." is shown (wrapped, not cut off) and the list is disabled.
3. Choose the monitor, check the box, OK: the images appear there; reopen: the choice is shown. Uncheck, OK: the images disappear; reopen: the monitor is still selected.
4. With only one monitor: the list is empty and disabled, the hint is shown.
5. German UI: "Bilder zeigen auf:" and the German hint.

## IMG4: Image display in the GUI Player (step 22, "Image display: GUI Player shows the images")

Windows with two monitors, a project with image elements (background and overlays), images display on the second monitor.

1. Toolbar: a "Hide All Images" button (image-off icon) right of Stop All; menu Play: "Hide All Images" below "Stop All" (German: "Alle Bilder Ausblenden"). Both hide background and overlays at once: the project's idle image is shown (black without one); the elements showing an overlay end completely, also their own music or sounds (the Player's element list shows them as stopped); other music keeps playing.
2. Stop All (toolbar or Escape): music stops, overlays stay until their elements are stopped or the images are hidden.
3. Drag the Player window onto the image monitor: the images disappear from it; drag it back: they come back. Minimize the Player (or hide it to the tray with `--minimized`) while it is on the image monitor: the images show there.
4. Start the Editor, change something in its settings (e.g. the volume), switch the Player's images off in its settings page: the Player keeps its choice; close the Editor, then the Player, start the Player again: the choice is still the Player's (not the Editor's older copy).
5. Choose an image file that can't be decoded (rename a text file to `.png`, use it in an element): the Player's messages window shows "Image file can't be read: ..." (German: "Bilddatei kann nicht gelesen werden: ..."); with the web controller connected, it shows the error too.
6. Close the Player while an image is shown: the image window closes, the process ends (Task Manager), the choice is saved.

## IMG5: Image commands of the web API (step 25, "Image display: image commands in the web API")

GUI Player with two monitors and web network on (port 11113), then the command line player. `curl` from a terminal.

1. `curl http://localhost:11113/api/state`: `images.available` is `true`, `screens` lists both monitors with their ids; the primary one has `selectable: false`.
2. `curl -X PUT -H "Content-Type: application/json" -d "{\"enabled\":true,\"screen\":\"<id of the second monitor>\"}" http://localhost:11113/api/images/display`: 204, the images appear there; the Player's settings page shows the choice; `/api/events` (open in a browser tab) sent an `images` event.
3. The same with `{"enabled":false}` (no screen): 204, the images disappear, the screen stays chosen (`images.screen`).
4. With the primary monitor's id: 400; with `"screen":"x"`: 404.
5. `curl -X POST http://localhost:11113/api/images/hide` while an overlay is shown: 204, all images are hidden.
6. Command line player: `/api/state` has `images.available: false`; both commands answer 409.

## IMG6: Images in the web controller (step 26, "Image display: images in the web controller")

GUI Player with two monitors, web controller in a browser (phone size and desktop size, light and dark), then the Foundry tab if available.

1. Player page: a card "Images" ("Bilder") between "Now playing" and "Volume" with a full-width button "Hide all images" (crossed-out picture icon), "Show images" and a screen list with the second monitor as "name (width × height)"; the primary monitor isn't offered.
2. Hide button while an overlay is shown: all images disappear in the Player's image window.
3. Uncheck / check "Show images": the image window disappears / comes back; the Player's settings page shows the same state; a second browser tab follows at once.
4. Move the Player window onto the second monitor: with no other screen left, the hint "No screen available: ..." appears instead of the list (with a third monitor: the list shows "Chosen screen (not available)" and the third one). Move the window back: the monitor is offered and selected again.
5. Rearrange the monitors in Windows' display settings (the image monitor moves to another position): the list still shows it selected, not "Chosen screen (not available)".
6. Block the request URL `*/api/images/display` (Chrome devtools, Network: right click, "Block request URL"), then toggle "Show images" or choose a screen: an error message appears and the checkbox / list goes back to the player's state.
7. Command line player: no "Images" card.
8. German browser: "Bilder", "Bilder anzeigen", "Bildschirm", "Alle Bilder ausblenden", "Gewählter Bildschirm (nicht verfügbar)".
9. Foundry tab (GM): the card looks right in the light and dark theme. Note: `npm run foundry:build` fails on Windows (upstream bug in `foundry/vite.config.ts`, fixed later on master); build the module on Linux.

## IMG7: Music and Sounds Explorers unchanged (step 27, "Image display: file types in one place")

Editor with a project, a music and a sounds library.

1. Music Explorer and Sounds Explorer list the same folders and files as before (music also `.pls`/`.m3u`, sounds not); the filters "used/unused in the project" still work.
2. Drag a music file and a sound file into a project: the file elements are music or sound as before.
3. Play a file from each explorer; "Open in editor", copy to the clipboard and dropping files onto a folder of each explorer use the right library.

## IMG8: Image elements in the Editor (step 29, "Image display: image elements in the Editor")

Editor with a project; images folder with a few pictures (landscape and portrait). Setting a file by drag & drop needs the Image File Explorer (step 30); until then use a project from the 3.4 image branch, which has image elements with files.

1. Project Explorer, context menu of a mode and of a sequential/parallel/choice container: "Add Image" ("Bild hinzufügen") adds "New Image" with a pink picture icon, lets you rename it and then opens its editor. A link to it shows the icon with the reference badge. Music lists, background sounds and macros have no such entry.
2. Editor of an image element: name, image file (empty box with the hint "Drag an image here from the Image File Explorer"), Layer, Scaling, Maximum size, "Hide all overlays", preview below. Renaming in the editor renames the tree node.
3. Background: maximum size disabled, "Hide all overlays" enabled; Overlay: the other way round.
4. With a file: the preview has the shape of the configured image screen (grey outside the screen area) and shows Fit/Fill/Stretch, overlay with its maximum size (type 35 in the size box: one undo step back to the old size).
5. Each change of layer, scaling or hiding overlays is one undo step; Undo/Redo update the boxes and the preview.
6. Project node's context menu: "Set Idle Image..." opens a file dialog in the images folder (filter "Images"); a file outside the folder gives the message "The image must be in the images directory ..."; "Remove Idle Image" is enabled only while the project has one; both can be undone. Missing idle image files appear in the error list.
7. German: "Bild", "Ebene", "Hintergrund"/"Einblendung", "Skalierung", "Ruhebild festlegen...", "Ruhebild entfernen".

## IMG9: Image File Explorer and Image Preview (step 30, "Image display: Image File Explorer and Image Preview")

Editor with a project; images folder with pictures in the folder and in a subfolder, plus a music and a sounds library.

1. Menu View: "Image File Explorer" and "Image Preview" ("Bilder Explorer", "Bildvorschau") below the Sound File Explorer; at the first start with this version both windows are closed. Each entry opens its window in the right area and is checked while the window is visible; clicking it again hides the window.
2. Image File Explorer ("Images Explorer"): root "Images" with folder icons and pink picture icons for the images (only image files); selecting an image shows it in the preview below after a moment, a folder shows black. A file that can't be decoded shows black, without a message. Refresh after adding a file in the file manager: it appears.
3. Change the images folder in the settings: the explorer shows the new folder.
4. Drag an image onto the editor of an image element: it gets the file (and the file's name while the title is still automatic). Drag two images or a folder onto it: refused.
5. Drag an image or a folder into the editor of a sequential/parallel/choice container: image elements titled like the files are added (a folder adds all images in it and its subfolders). Into the editor of a music list or background sounds: refused (no drop cursor).
6. Drag an image onto the Music or Sounds Explorer, from the Image File Explorer and from Windows Explorer: refused, nothing is copied or moved. Music and sound files can still be copied between the two explorers and into editors as before.
6a. Drag images (or a folder) from the images folder in Windows Explorer into a container editor: image elements are added. Images from elsewhere: the message names the music, sounds and images folders. Into a music list editor: nothing is added.
6b. With the Image Preview visible, choose another image screen in the Player's settings (the Editor gets the settings): the preview takes the new screen's shape.
7. Image Preview: play an element with a background image and one with an overlay in the Editor: the preview shows them like the image screen (its shape, fit modes, overlays in the bottom row). "Hide All Images" ("Alle Bilder ausblenden") hides them and ends the overlay's element.
8. Hide the preview window (or put another tab in front of it) and play an image: no error; show it again: it shows the current images. With the preview hidden, an element with an overlay still waits for the overlay (as on a player's screen).
9. Close the Editor with both windows open and start it again: both windows are back in their place; close it with both hidden: they stay hidden.

## IMG10: Image elements stay out of music lists (review fixes of step 29, "Image display: image element review fixes")

Editor with a project that has a mode with a sequential container holding an image element, and a music list.

1. Project Explorer: drag the image node (move, Ctrl copy, Ctrl+Shift link) onto the music list node: refused (no drop highlight); onto another sequential/parallel/choice container: works. Copy the image node and paste into the music list: "Paste" disabled or nothing pasted. The same with a mode element whose start element is an image.
2. Drag the image row from the container's editor into the music list's editor: nothing is added (as before).
3. Main window, menu Edit with the project node selected: "Remove Idle Image" is disabled while the project has no idle image, enabled once it has one.
4. "Set Idle Image...": type the name of a non-image file inside the images folder (e.g. `notes.txt`): the message "This is not an image file: ..." ("Das ist keine Bilddatei: ...") appears, nothing changes.
5. Open the editor of an image through a link first, then "Edit" on the image's mode element node, rename in the editor: the mode element node gets the new name too.
