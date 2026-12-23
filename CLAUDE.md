# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Ares (Aural RPG Experience System) plays music and sounds during pen & paper RPG sessions: an **Editor** defines projects (modes, elements, triggers), a **Player** plays them, and **Controllers** (Java Swing, Android, .NET plugins) remote-control the Player.

This repository is a **fork** (`origin` = garin1000/Ares) of the original project (`upstream` = JoergRue/Ares). The fork fixes Editor bugs and adds features: **light effects** (remote control of the Jinx! LED software, http://www.live-leds.de/, via tpm2.net UDP packets) and **image display**. Upstream `master` has been inactive since 2017-10; everything after commit `34cf3a2` is fork work. See "Branches" under Engineering conventions for where each part lives.

See [HowToBuild.md](HowToBuild.md) for per-platform build details and [Modules.md](Modules.md) for a description of every assembly.

## Building

The main Windows Editor + Player solution is `Ares.sln` (.NET Framework 4.x WinForms, mostly C#). Build with Visual Studio or MSBuild:

```
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" Ares.sln /restore /t:Build /p:Configuration=Debug /p:TargetFrameworkVersion=v4.8 /p:TargetFrameworkProfile= /v:m /nologo "/flp:LogFile=tmp\build.log;Verbosity=normal"
```

- The projects target .NET 4.0 / 4.0 Client Profile / 4.5. VS 2022 has no reference assemblies for those (error MSB3644), and Microsoft no longer offers the developer packs. The `/p:TargetFrameworkVersion=v4.8 /p:TargetFrameworkProfile=` override builds everything against the installed 4.8 pack without changing any project file. Verified 2026-12-19 on `bugfix/editor-bugs`: 0 warnings, 0 errors.
- In PowerShell, call it with `& "C:\...\MSBuild.exe" ...`; the full log lands in `tmp\build.log`.

- Output goes to `bin/Debug` or `bin/Release` (shared top-level `bin/`, not per project). To run, the native/third-party files from `Libraries/` (Bass, etc.) must be copied manually into the output directory.
- `Ares.AudioSource.Freesound/ApiKey.cs` is git-ignored and must exist locally for the solution to build (template: `ApiKey.example.cs`).
- Other solutions: `Ares.MonoPlayer.sln` (Linux player, outputs `bin/Mono_*`), `Ares.AndroidPlayer.sln` (Xamarin), `Ares.Controllers.sln` (MeisterGeister plugin), `Ares_MediaPortal.sln`, `Ares.GlobalDB.sln` (online tags DB, ServiceStack), `Ares_Test.sln`.
- Java Controller: `Ares.Controller/` (ant builds in `Ares.Controllers/ant` and `Ares.Controller/ant`).
- **Windows installer:** `powershell -ExecutionPolicy Bypass -File .\Build_Setup_Windows.ps1 -Version <x.y.z>` (use the current version from `ChangeLog.txt` unless releasing a new one). It stamps the version into `AssemblyInfo.cs`/`Setup\*.iss`/`Version.java` (`-SkipVersionStamp` to skip), rebuilds `Ares.sln` in Release with the v4.8 override, copies the files to `build\Ares\Player_Editor` and runs Inno Setup 5 → `build\output\Ares-<x.y.z>-Setup.exe`. Logs: `tmp\setup-build.log`, `tmp\setup-iscc.log`. Verified 2026-12-19 with 3.4.0.
  - Not included: Mono/Linux player, MeisterGeister plugin, portable zips, source zip. The Java Controller is included only if `build\Ares\Controller\Ares.Controller.exe` exists (needs JDK + ant: `Ares.Controller/Ares.Controller/ant`, target `prepareSetup`); otherwise `Ares_Setup.iss` drops the Controller component.
  - Unsigned by default. `-Sign -SignToolDir <dir of signtool.exe>` passes `/DSIGN` and the `signscript` tool (`CodeSigning\sign.cmd`, needs the git-ignored certificate); untested.
- Old full release pipeline (former author's machine, hardcoded tool paths): `Build_All.cmd <x.y.z>` / `Prepare_Setup.cmd` (ant + NAnt `Ares.build` + Inno Setup, signs via `/DSIGN`).

## Tests

Historically there is no unit-test framework. `Ares_Test.sln` holds console programs (`Ares.TagsImportTest`, `Ares.GlobalDbImportTest`, `Ares.GlobalDbUploadTest`) that exercise tag import / the online DB; `Ares.AudioSource.Test` is a sample `IAudioSource` plugin, not a test suite.

**Unit tests:** MSTest project `Ares.Tests` in `Ares.sln`. It is SDK-style, targets `net48`, and uses MSTest 2.2.7 and Microsoft.NET.Test.Sdk 16.11.0, both in the local NuGet cache.
- It is built only in the **Debug** solution configuration. Release, and with it `Build_Setup_Windows.ps1`, skips it and needs no NuGet restore. That is why the Debug build command above has `/restore`.
- Its output goes to `Ares.Tests\bin\Debug\net48\`, not the shared `bin\`, so test assemblies never end up in the installer.
- Folders mirror the code under test, e.g. `Ares.Tests\Editor\Actions\` for `Ares.Editor.Actions`. Add a `ProjectReference` when a test needs another assembly. Currently referenced: `Ares.Data`, `Ares.Editor.Actions`, `Ares.Playing`, `Ares.Players`, `Ares.TagsImport`, `Ares.Editor.Controls`, `Ares.Settings`, `Ares.ModelInfo` and `Ares.CommonGUI`. Don't reference the x86 `Ares.Editor` exe: it causes a platform-mismatch warning. Move testable logic into an AnyCPU assembly instead.
- WinForms controls from `Ares.Editor.Controls` can be tested by hosting them in a `Form` (`CreateControl()`). See `Editor\Controls\ContainerControlTests.cs`, which sends keys through the protected `OnKeyDown` via reflection. Tests that need real row bounds (drag & drop hit tests) show the form off-screen (`StartPosition = Manual`, `Location = (-10000, -10000)`) and dispose it in `[TestCleanup]`; assert the hit-test type so the drop point really lands where intended.
- `Actions.Instance` is a singleton: call `Actions.Instance.Clear()` in `[TestInitialize]`.
- Test the non-GUI layers directly: `Ares.Data`, `Ares.Editor.Actions` (actions, undo/redo, `Actions`), `Ares.TagsImport` (`FileOperations`), and `Ares.ModelChecks` (import/export).
- File-system tests work in a fresh temp directory per test and delete it afterwards.
- `Ares.Tests` is built as x86 and copies `Libraries\SQLite.Interop.dll` (native, x86 only) to its output, so tag tests can run on a fresh tags DB in a temp directory (see `ChangeFileTagsActionTests`).

Run with Visual Studio's bundled runner. Add `/Tests:<name>` to run a single test.

```
"C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\Extensions\TestPlatform\vstest.console.exe" Ares.Tests\bin\Debug\net48\Ares.Tests.dll
```

For a quick test-only rebuild, use `MSBuild.exe Ares.Tests\Ares.Tests.csproj /t:Build /p:Configuration=Debug /p:TargetFrameworkVersion=v4.8 /p:TargetFrameworkProfile=`. The gate still needs the full solution build.

## Java Controller

`Ares.Controller/Ares.Controllers` is the shared library (network protocol, also used by the Android controller), `Ares.Controller/Ares.Controller` the Swing Windows Controller. Toolchain: JDK 8, ant 1.10.18 and launch4j 3.50, under `%LOCALAPPDATA%\Programs` (JDK under `C:\Program Files\Java`).

Build in Git Bash from the repo root, library first (`test` runs the checks):

```
JAVA_HOME="/c/Program Files/Java/jdk1.8.0_161" "/c/Users/Norbert/AppData/Local/Programs/apache-ant-1.10.18/bin/ant" -f Ares.Controller/Ares.Controllers/ant/build.xml jar test -logfile tmp/ant-controllers.log
JAVA_HOME="/c/Program Files/Java/jdk1.8.0_161" "/c/Users/Norbert/AppData/Local/Programs/apache-ant-1.10.18/bin/ant" -f Ares.Controller/Ares.Controller/ant/build.xml "-Dlaunch4j.dir=C:/Users/Norbert/AppData/Local/Programs/launch4j" makeWindowsExe -logfile tmp/ant-controller.log
```

- Both must end with `BUILD SUCCESSFUL`. Baseline output of each `javac`: the `includeantruntime` notice and the bootstrap-class-path warning (`1 warning`), nothing else. Recompiling `MainFrame`/`OptionsDialog` also prints the "unchecked or unsafe operations" note (raw `JComboBox` calls that existed before); that's part of the baseline.
- **Never run ant `clean`:** it deletes the repo-level `build/`, including the installer staging. The library build replaces the token `1.0.0` in `Version.java` (a no-op once the version is stamped).
- Java sources: ASCII, CRLF, no BOM, Java 1.6 syntax only (no diamond, lambdas, try-with-resources, multi-catch, switch on strings). `.properties` are ISO-8859-1: edit only those in `src/.../util/` (`source/.../util/` in the Controller); the build regenerates `resources/...`, which is committed too. The German `localization_de.properties` contains raw Latin-1 umlauts, so Edit/Write refuse it. Adding ASCII lines (umlauts as `\u00fc` etc.) needs a byte-preserving shell edit, an exception to the no-shell-writes rule that the user approved once for step 12b. Use `sed -b -i` (without `-b`, Git Bash's sed silently turns CRLF into LF), then check that `git diff --numstat` shows only the added lines.
- **Tests:** no JUnit. `main`-based check classes under `Ares.Controller/Ares.Controllers/test/`, run by the ant target `test` (output in `build/javatestclasses`, never in the jar). Protocol checks compare against golden byte vectors shared with `Ares.Tests` (`Ares.Tests/Players/ImageScreenProtocol.golden.txt`). Swing GUI is verified manually.
- **TCP protocol rules:** never raise `PLAYER_VERSION`/`NEEDED_SERVER_VERSION` (the other side rejects any other version). Neither side can skip an unknown command that carries data, so a new command with data is sent only after the other side announced support (e.g. images: 17 → 21, then 18). A multi-part message goes out in one write.

## Architecture

Layering (Windows): `Ares.Data` (model + XML persistence) → `Ares.Playing` (playback via Un4Seen Bass) → `Ares.Players` (Controller TCP protocol, web server) → `Ares.Player` (WinForms GUI). The Editor uses `Ares.Data` + `Ares.Playing` (to preview) + `Ares.Editor.Actions` (all editing logic as command-pattern actions providing undo/redo) + `Ares.Editor.Controls` + `Ares.Editor` (DockPanel Suite GUI). `Ares.Settings` holds the app settings (XML), `Ares.ModelChecks` (assembly name `Ares.ModelInfo`) validates projects for the Editor error window / Player messages.

### Element model and visitor

Project content is a tree of elements (`Ares.Data`). Public interfaces live in `Interfaces.cs` / `HigherLevelInterfaces.cs`; implementations are `internal` and created only via `ElementFactory` (both `Create*(title)` and `Create*(XmlReader)`, plus the generic XML dispatch in `ElementFactory`). Each element implements `WriteToXml` and `Visit(IElementVisitor)`.

Adding a new element type (as done for `ILightEffects`) touches many places:
- `Ares.Data`: interface, implementation class, `IElementVisitor.Visit*` method, `ElementFactory`, container support (`Containers.cs`).
- Every `IElementVisitor` implementer: `Ares.Data/Containers.cs` (`FileElementSearcher`), `Ares.ModelChecks` (`FileLists`, `FileSearch`, plus `FileChecks`, `ReferenceChecks`), `Ares.Playing/Player.cs` (`ElementPlayerBase` and its subclasses `ElementPlayer`, `MusicPlayer`, `MacroPlayer`). `ElementPlayer` delegates actual playback to an `IElementPlayerClient` (`StartElementPlayer`), so a new playable type also needs a method on `IElementPlayerClient`.
- Editor: editor form under `Ares.Editor/ElementEditors/` registered in `Editors.cs`, creation/menu entries in `ProjectExplorer.cs`, undo actions in `Ares.Editor.Actions`, icons in `ImageResources.resx`, strings in `StringResources.resx` **and** `StringResources.de.resx` (the app is localized English/German).

### Platform-specific project files

`Ares.Data`, `Ares.Playing`, `Ares.Editor.Actions`, etc. have separate `*_Mono.csproj` / `*_Android.csproj` files with their own explicit `<Compile Include>` lists. New source files added to the main `.csproj` are **not** picked up automatically there; the light-effects files (e.g. `Ares.Data/LightEffects.cs`, `Ares.Playing/LightEffectsPlayer.cs`) are currently only in the Windows project files.

### Light effects (fork-specific, branch `feature/light-effects`)

- Model: `Ares.Data/LightEffects.cs` — each property (master brightness, left/right mix, left scene, right scene) has a `Sets*` flag; only flagged values are applied when played.
- Playback: `Ares.Playing/LightEffectsPlayer.cs` is a singleton held by `PlayingModule` (`Playing.cs`). It keeps the current light state and sends tpm2.net "Jinx! remote control" packets synchronously over UDP (fire-and-forget, errors swallowed). Each change is sent, followed 50 ms later by a state packet without scene changes. Played via `StartElementPlayer.PlayLightEffects`; `MusicPlayer`/`MacroPlayer` throw `NotImplementedException` for light effects.
- Target host/port: `Ares.Settings` (`Tpm2NetTargetHost`/`Tpm2NetTargetPort`, default `localhost:65506`), editable in the Player's `LightEffectsPage`.

### Image display (fork-specific, branch `feature/image-display`)

Design and status (behaviour table, lock rules L1–L4, screen selection, TCP commands 17/18/19/21): `docs/IMAGE_DISPLAY.md`. Implemented; manual checks `IMG<n>` in `bugs/MANUAL_TESTS.md`.
- Model: `Ares.Data/ImageEffect.cs` (`IImageEffect`: file path relative to the images directory, layer background/overlay, fit mode, maximum size, hides overlays); `IProject.IdleImageFilePath`. Images directory and display settings in `Ares.Settings` (`ImagesDirectory`, `ImageDisplayEnabled`, `ImageDisplayScreen`).
- Playback: `Ares.Playing/ImageComposition.cs` (pure state: background, overlays, idle image) inside `ImagePlayer.cs`, which notifies an `IImageDisplay` (pull model: the display fetches `PlayingModule.GetImageComposition()`). Never report errors or call the display while holding `ImagePlayer`'s lock. Stop All keeps overlays (`StopAllExceptOverlays`); `HideAllImages` removes them.
- Display (`Ares.CommonGUI`, Windows only where it touches screens): `ImageScreenHost` (full-screen window on its own STA thread), `ImageDisplay` (a player's screen choice; shared by the command-line and WinForms players, so `Ares.CommonGUI` references `Ares.Players`), `ImageDisplayFanOut` + `ImageCompositionView` (decode off the UI thread, draw), `ImageThumbnail`, pure `ImageLayout`/`ScreenSelection`.
- Editor: `ImageEffectEditor`, `ImageExplorer`, `ImagePreviewWindow` and `Ares.CommonGUI/ImagesSettingsPage` (players' screen choice) are built in code (no designer files); the images-directory row on the general page of `SettingsDialog` too (`AddImagesDirectoryRow`, copied from the sounds row because the layout is localized in the resx files); menu items and icons for images are added in code too (`ImageElementIcons`, named icon indices instead of literals). File-type decisions live in `Ares.Editor.Actions/FileTypes.cs`. `Ares.ModelChecks/ImageFiles.cs` holds the extensions, the "inside the images directory" path check and which containers accept images.
- WinForms Player: `Ares.Player/PlayerImages.cs` (partial class, `#if !MONO`): host, `IImageControlClient`, excluded window screen, Hide All button, settings page.

## Conventions

- Visual Studio designer files (`*.Designer.cs`, `*.resx`) often get large churn diffs when regenerated; keep that in mind when reviewing or diffing. Edit them minimally by hand; never let a designer regeneration ride along with a fix.
- Source files carry a GPL license header; new fork files use the Norbert Langermann / Joerg Ruedenauer header seen in `Ares.Data/LightEffects.cs` (on `feature/light-effects`).
- Source files are UTF-8 **with BOM** and **CRLF** line endings. Keep both when editing and use them for new files.

## Engineering conventions

- **TDD mandatory, strictly test-first.** Red → green → refactor, in that order, for every unit of behavior, bug fixes included: first a test that reproduces the bug, then the fix.
  - **Red must fail for the right reason.** Run the test and *read* the failure. It must be the assertion about the behavior under test, not a compile error, a wrong path, an unrelated exception, or a test that never ran. A test naming a method that doesn't exist yet fails to compile; that is a legitimate first red only until the signature exists. You must still see the assertion fail before writing the body. A red nobody read is not a red.
  - **Green minimally.** Write the least code that turns the test green, run it, confirm it.
  - **Refactor green.** Restructure only with the suite passing. A refactor changes structure, never behavior.
  - **Delegated work must show its reds.** An implementing subagent's report MUST contain the actual RED output for each test it wrote and the GREEN output afterwards, verbatim, not summarized. A report without them is rejected and the work redone.
  - **GUI-only behavior** (WinForms event handlers, context-menu state, drag & drop) often can't be unit-tested without a UI harness. First try to move the decision into a testable method (e.g. "may this node be deleted?") and test that. What remains GUI-only gets manual verification steps in `bugs/MANUAL_TESTS.md`, and the fix is reported as "built, not verified in the running app" until the user has checked it.
  - **`bugs/MANUAL_TESTS.md` holds only open checks, no history.** Each fix gets one section: the issue ID, a title, the commit, and numbered steps. When the user reports an entry as passed, delete the section, set the issue's status to "fixed, verified" in its `bugs/ISSUES.md` row and in `bugs/issues/<ID>.md`, and commit all of them. If a step fails, it stays, the failure is noted under it, and the issue is reopened.
  - **Feature work without an issue** (e.g. image display) gets sections `## IMG<n>: <title> (<commit>)` in `bugs/MANUAL_TESTS.md`, numbered in order, with no issue file. When one passes, just delete the section.
- **Minimal, focused changes.** This is legacy upstream code. Fix the issue at hand, no drive-by refactoring or reformatting, so diffs stay reviewable and portable between `master` and the upstream-based bugfix branches.
- **Human-readable code.** Intention-revealing names, small single-purpose methods, early returns over deep nesting.
- **English** for code, identifiers, comments and commit messages. User-visible strings go into `StringResources.resx` **and** `StringResources.de.resx`.
- **YAGNI / KISS.** Build what is needed now.
- **Branches.** `master` is upstream's last commit `34cf3a2` plus the Editor fixes (formerly branch `bugfix/editor-bugs`). Features live on their own branches off `master`: `feature/light-effects`, `feature/image-display`. Merge `master` into a feature branch to pick up fixes; a feature reaches `master` only when the user decides so. **All fixes go sequentially onto `master`. Never create a branch per fix.** One commit per fixed issue, referencing its ID from `bugs/ISSUES.md` (e.g. "Fix F1: ..."), made only after the gate passes. Never push without being asked.
- **ChangeLog for every version.** Each new version gets an entry at the top of `ChangeLog.txt` and the same entry in German at the top of `ChangeLog_de.txt` (the installer ships both), in the existing style: `Version x.y.z`, the dashed line, then `- <Area>: <change>` lines (areas like `General`, `Editor`, `Player`, `Editor/Player`, `Controller/Android`; fixes as `Editor: Bugfix: ...`), wrapped to the width of the dashed line with a two-space indent on continuation lines, and a blank line before the previous version. Describe what the user notices, not issue IDs or internals; group many small related fixes into one line. The entry goes into the "Version x.y.z" commit together with the version stamp.

## Reviews and severity

Ares is a **desktop application** used **live during game sessions**. Rate findings against that model, not a web-app checklist:

- **Single local user, full trust.** No accounts, roles or privilege boundary in the Editor.
- **Trust boundaries that do exist:** files the user opens (`.ares` projects, `.apkg` packages: zip-slip, crafted paths), downloaded content (Freesound, online tags DB), and the **Player's network interfaces** (controller TCP protocol, web server, UDP), which are reachable from the LAN.
- **Rate UP:** data loss or silent corruption: the user's music/sound library on disk, the shared tags database (not part of the project, so "don't save" can't undo it), project files, the unsaved-changes guard, undo/redo correctness, and wrong element modified. Also crashes or hangs of the **Player during a session**: unlike a typical desktop app, "just restart it" interrupts a running game.
- **Rate DOWN:** Editor crashes in rare edge cases with no data loss, cosmetic glitches.

Review process:
- **Findings live in `bugs/`, one file per issue.** `bugs/issues/<ID>.md` holds the details: heading `# <ID>: <title>`, status (**Checked** = traced in code, **Plausible** = not fully confirmed, **Reported** = from a reviewer, not re-verified), severity and area, then *Where* (`file:line`), *Problem*, *Repro*, *Fix*, later *Fixed* notes. Each issue also has one row, its ID linked to the file, in the matching tier table of the index `bugs/ISSUES.md`. Keep those tables and the index's "Not reviewed yet" list current.
  - **Never read all issue files.** Read `bugs/ISSUES.md` and only the issue files you need.
  - A status or severity change updates both the row in `bugs/ISSUES.md` and the issue file.
  - A new ID is the next free number of its area prefix (E, U, T, F, W, X, S, P, V, R, M); check with Glob on `bugs/issues/<prefix>*.md`.
- **Verify before reporting.** A reviewer's finding is a claim until traced in the code. Report it with its status, never upgraded silently.
- **Independent review of each fix:** after a fix is green, hand the diff (not your conclusions) to one review agent. Look for regressions, missed call sites and missing tests.
- **Agents:** at most one at a time, narrow explicit scope, a short report (≈150 words), detailed results written to files rather than into the chat. Include the **Command hygiene** section below in every agent prompt.

## Command hygiene (all sessions and agents)

- **Use the native tools for files.** Read files with **Read** (with `offset`/`limit` for big files like `ProjectExplorer.cs`), search with **Grep**/**Glob**, change files with **Edit**/**Write**. Never `cat`/`head`/`tail`/`sed -n` a file, and never write through the shell (`>`, `>>`, `tee`, `sed -i`, heredocs). Shell writes bypass the permission system and the harness's file-state tracking. `head`/`tail`/`grep` are fine as filters on a *command's* output (`MSBuild ... | tail -20`).
- **A denied command is information, not an obstacle to route around.** Don't retry the same thing with a different spelling (`git -C`, `perl` instead of `grep`, `powershell -Command` from Bash). Use the native tools, a genuinely different approach, or report the blocker.
- **Shells.** Bash is Git Bash (POSIX syntax, `/c/...` paths); PowerShell 5.1 is also available. Quote tool paths containing spaces (MSBuild, vstest). You start in the repo root: don't prefix commands with `cd <repo> &&`, and never combine `cd` with `git`.
- **Keep commands simple and flat.** No shell loops (`for`/`while`), subshells or brace groups, `$(...)` expansion, `xargs`/`find -exec`, or interpreters (`python`, `perl`, `node -e`, `bash -c`). Use globs, the tool's own multi-file arguments, or the native tools instead. Simple commands are easy to approve and to allowlist later.
- **An empty `grep` result doesn't prove absence.** Claude Code's `grep` skips files it considers binary (`-I`). Re-check with `grep -a` or the native Grep tool before concluding a symbol is missing.
- **Scratch output goes to the repo-local `tmp/`** (gitignored): build and test logs, review findings, temporary files. Not the system temp directory.
- **Keep the output of expensive runs.** Use the tool's own log option (`MSBuild ... /fileLogger /fileLoggerParameters:LogFile=tmp\build.log`) instead of re-running a build to recover a line.
- **Subagents never mutate git state.** No `commit`, `checkout`, `reset`, `stash`, `rebase`, `push`, `clean`. They leave changes in the working tree; committing is the main session's call after the gate passes.
- **Never touch the user's real library.** Tests and experiments that delete, move or overwrite files run only on temp copies, never on the configured music/sound directories or the real tags database.

## Required gate (before any commit or "done" claim)

1. Build: the MSBuild command from "Building" (with the v4.8 override) succeeds with 0 errors and no new warnings (baseline: 0 warnings).
2. Tests: all `Ares.Tests` tests pass (command in "Tests" above).
3. If a touched file is also listed in a `*_Mono.csproj`/`*_Android.csproj`, or a new file belongs there, the matching project file is updated.
4. For GUI-affecting fixes: manual verification steps are added to `bugs/MANUAL_TESTS.md` in the same commit, and the result is reported as unverified until the user confirms them in the running Editor.
5. If `Ares.Controller/` is touched: both Java builds from "Java Controller" succeed with only the baseline `javac` output, and `git status` shows `resources/` changes only for edited `.properties`.
