# Moonscraper Chart Editor (Geomitron fork)

Geo's fork of FireFox2000000/Moonscraper-Chart-Editor. Its releases come from the branch `geomitron`. A fork build must never look official or replace an official install.

## Boundaries

- Keep `master` an exact copy of upstream `master`: update it with GitHub's Sync fork, and start every upstream PR branch from it. Never use Sync fork on `geomitron`, whose history is linear.
- Keep the fork's label (`Globals.applicationBranchName = "Geomitron"`, shown after the version in the window title and the program info), its own Open with entry (`FileTypeRegistration_Windows`, ProgIDs `MoonscraperChartEditorGeomitron.<ext>`), and the zip package: the official installer's `AppId` would replace an official install.
- Commit no test hook or batch test script: copy it into `Assets/Editor` (a build hook into `Assets/Scripts`) for one run, then delete it. A build hook catches its own exceptions and quits, and sets `ChartEditor`'s private `_ignoreExceptions` to true by reflection so no exception opens the "Oops" dialog: a failed run then ends by itself instead of leaving the dialog on screen.
- Discard the change Unity makes to `ProjectSettings/UnityConnectSettings.asset` when it opens the project.
- A run of a built Moonscraper uses the real user's settings: the folder `%USERPROFILE%\AppData\LocalLow\FireFox Dev\Moonscraper Chart Editor` (config.ini, controls.json, autosave and audio cache files), the registry key `HKCU\Software\FireFox Dev\Moonscraper Chart Editor` (window placement), and the Open with entries under `HKCU\Software\Classes`. Back them up right before each run and restore them right after. The Unity batch build touches none of them.

## Branch layout

`geomitron` is upstream `master`, then each open upstream PR's commits as a group (cherry-picks of the PR branch, in its order), then the fork's own commits, with a version commit for each release.

- Before each build, `git fetch origin` and `git fetch fork`. If an open PR's branch changed, replace its group: branch at the commit below the group, `git cherry-pick <upstream base>..fork/<pr-branch>`, then `git cherry-pick <group's last commit>..geomitron`; check that `git diff geomitron <new>` shows only the PR's change, then move `geomitron` there and force-push.
- Rebase onto upstream: `git rebase origin/master` on `geomitron`, then force-push. A PR upstream merged unchanged drops out by itself; drop a squash-merged PR's group first (`git rebase --onto <parent of its first commit> <its last commit>`). When upstream's version changes, keep upstream's `bundleVersion`.
- A fork-only feature: a branch off `geomitron`, rebased onto it when done and merged with `--ff-only`.

## Commands

- Unity 2018.4.23f1. Activate Unity Personal in the editor's own sign-in window: Unity Hub's license doesn't work in 2018.4.
- Build (about 2 minutes): `env '7-Zip=C:\Program Files\7-Zip\7z.exe' Unity.exe -batchmode -quit -logFile <log> -projectPath "<checkout>/Moonscraper Chart Editor" -executeMethod BuildManager.BuildWindows64 -moonscraperBuildPath <dir>`. The zip step reads 7-Zip's path from the variable `7-Zip`, which Bash can't `export`; without it the build succeeds and logs an assertion.
- Batch test: copy the script into `Assets/Editor`, run Unity as above with `-executeMethod <Class>.Run <its arguments>` in place of the build method, then delete the script.

## Versions and releases

- A version is upstream's plus a fourth part: `1.5.13.1`, `1.5.13.2`, then `1.5.14.1` on upstream 1.5.14. The update checker (`ApplicationUpdateManager`) compares `bundleVersion` with the latest non-prerelease tag on Geomitron/Moonscraper-Chart-Editor as a `System.Version`, so a tag is the plain version, without `v`.
- Release: one commit setting `bundleVersion` in `ProjectSettings/ProjectSettings.asset` (edit it with a file-edit tool: `sed -i` in Git Bash rewrites its CRLF line endings). Build from that commit, push `geomitron`, tag the commit with the plain version, then `gh release create <version> -R Geomitron/Moonscraper-Chart-Editor --verify-tag --title "Moonscraper Chart Editor v<version> Geomitron" --notes-file <notes> <zip>`, with the asset named `Moonscraper.Chart.Editor.v<version>.Geomitron.Win64.zip`. Then run the downloaded zip's build: its log says "Application is considered to be the same or newer than the latest release".

## Verify in a build

- Start the built exe with `-logFile <log> "<chart or .sng>"`: it opens the file, and the log says "Total load time".
- Moonscraper sets its window title only when its window has focus at start. Without focus, answer a message box by posting `WM_COMMAND` with the button's id (Yes 6, No 7, Cancel 2) to the process's visible `#32770` window, and close the editor by posting `WM_CLOSE` to its `UnityWndClass` window.
- Clone Hero 1.1 plays one song straight from its command line, started from its own folder: `--song "<folder>" --player <instrument>,<difficulty>` (guitar, bass, rhythm, guitarcoop, keys, drums, prodrums, and the 6fret variants; expert to easy). The folder must contain notes.mid or notes.chart, song.ini and audio: unpack a `.sng` first (each file's bytes XOR `mask[i & 15] ^ (i & 0xFF)`, with `i` counted from the file's start; the metadata becomes song.ini under `[song]`). Its Player.log says `Loading Song: <artist> - <name>` once the song loaded.

## Behavior Geo decided

- Song metadata lives only in song.ini (`Song.iniProperties`). `[Song]` contains only Resolution, and Length when the chart already has it. Saving writes the chart's original bytes when nothing after `[Song]` changed, so a metadata edit never changes the chart file's hash.
- song.ini is written in the spec's key order (`SongIniKeys`), and a key without a value is left out. Song Properties lists the keys from `SongPropertiesRows`, with the rare ones behind "Show all keys".
- Difficulty tags are added only for instruments with notes, and never as `-1`.
- A new chart (File > New, and the chart Moonscraper starts with) gets the song.ini keys listed under "New Chart song.ini" in Settings > Editor (`NewSongIniList`, saved in config.ini's `[New Song song.ini]`), read as an opened song.ini's are, and has no difficulty, preview times or genre unless the list sets them. Opening a chart never applies them.
- A `.sng` is saved in place: a save that changes only the chart rewrites the file's end through `sng_save.journal`, and any other save writes a new copy and swaps it in with `File.Replace`. A `.sng` holding notes.mid is saved as a new `.sng` holding notes.chart. No song.ini beside a `.sng` is read or written.
- Discord status is on by default, with "Show Activity on Discord:" in Settings > Editor to turn it off. `DiscordStatus.ApplicationId` is Geo's Discord application.
- A click on the time in the top right copies it in the pattern set in "Copied Time Format" in Settings > Editor (`TimelineMovementController.FormatTime`): `mm:ss.ff` by default, the time as the screen shows it under an hour, and `fff` alone gives whole milliseconds, as song.ini's preview_start_time takes them. It shows "TIME COPIED: " and the copied text, and copies nothing while the time shows "No audio".
- In Song view, a Shift+click range covers only the clicked object's group: events (left of the highway), sections (right), or BPM markers and time signatures (middle). Its anchor is `SongObjectHelper.FindClosestPosition`'s, as for notes. Ctrl+Shift+click adds the range; there is no Alt+click deselect.
- Equal Spacing in Song view's "Selection" panel spaces every selected event, phrase markers included, between the first and last. An event that lands on an unselected one with the same title merges into it. A selection that includes a comment shows no Selection panel, since Equal Spacing doesn't move comments.
- Esc closes an open menu bar menu and keeps the selection. In a text box, the first Esc ends its editing and leaves the text box; the next Esc closes Song Properties, Settings or another popup menu, or runs "Deselect All". Esc doesn't close Unity dropdown lists.
- The song speed shortcuts default to Period and Comma, with `]` and `[` as second keys. A saved controls.json keeps its own keys.
- "Notes:" counts the way Chorus does (`Chart.GetNoteCount`): every note on a drums chart, each pad and each kick (a 2x kick is one kick), and one per tick on any other chart.
- A new chart's first save records audio overrides only for audio the user loaded, and loads the folder's Clone Hero-named audio (`song.ogg`, `guitar.ogg`) into the open chart for each audio instrument still empty, so it plays at once. Every other save and clearing audio later behave as before.
- Comments (the class `Comment`, kept by `Comments`; the autosave carries them in `autosave_comments.json`): Ctrl + M ("Add Comment") opens the "Add Comment" popup for the tick under the mouse on the highway, snapped to Step as the placement indicator snaps, and stops playback as every popup does. With the mouse off the highway (outside its rails, past its far end, or over a panel or menu), the comment goes at the strikeline's tick snapped to Step, or a paused-on chart note's own tick. The popup's text box wraps the comment over its six lines, and Enter adds the comment, which is one line, and selects only it. A comment belongs to one instrument and difficulty, as a solo marker does, and shows as a see-through orange flag on the left of the highway, stacked over its tick's other comments in Chart view and over its tick's global events too in Song view, and as an orange mark on the left half of the timeline bar, which takes no click of its own: a click there jumps as anywhere on the bar.
- Comments live only in `comments.json` in Moonscraper's settings folder, one entry per opened file's path (a `.mid` and a `.sng` under their own), written at each change and never into the chart. Ctrl+Z undoes them in order with chart edits, but they never mark the chart unsaved. Save As copies them to the new path; a new chart keeps them in the editor until its first save.
- A comment's flag is worked on like an event's: select, drag snapping to Step, box select, Delete, Cut, the Eraser, copy and paste onto the open chart. Releasing a click on it without dragging selects it and opens "Edit Comment". Tools > Comments (added in code by `CommentsMenus`) lists every chart's comments exactly as Copy All copies them (`Comments.GetCopiedList`): "<artist> - <name>", with "Unknown Artist" or "Unknown Name" for a missing one, then each chart's name ("Expert Guitar") above its comments by time, each `- <time>: <text>` in the Copied Time Format. Delete All asks first, and Ctrl+Z brings the comments back until the difficulty is switched.
- Mute and Solo (Settings > Audio) are remembered for each chart on this computer, in `stem_mute.json` in Moonscraper's settings folder, not in the chart's files (`StemMute`; the chart is its path without the extension). Opening a chart brings back the Mute and Solo it had when it was last open, and a chart opened for the first time starts with every part playing.
