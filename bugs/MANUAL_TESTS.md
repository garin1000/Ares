# Manual tests: image display (Ares 4 port)

Open checks only; a section is deleted when it passed. Fork-only file (whether it goes into a PR is decided later).

## IMG1: Image window on the chosen screen (step 18, "Image display: image window and its host")

Possible once the GUI Player opens the window (step 22). Windows with two monitors; Linux/X11 if available.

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
2. "..." opens the folder picker at the current images folder; choosing another folder shows it in the row; OK, reopen the dialog: the new folder is shown. Cancel keeps the old one.
