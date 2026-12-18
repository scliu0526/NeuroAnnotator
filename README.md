<p align="right"><a href="README.zh-TW.md">繁體中文</a></p>

# NeuroAnnotator

NeuroAnnotator is a fully offline Windows desktop application for manually annotating image datasets. It supports independent, named classification (CLA), object-detection (OBD), and segmentation (SEG) annotation sets over one shared image pool.

> The first release deliberately excludes model training, inference, auto-annotation, cloud storage, accounts, telemetry, and automatic updates.

## Features

- Import PNG, JPG, JPEG, and BMP files or folders with visible progress. PNG/JPG/JPEG files retain their format; BMP files are converted to PNG.
- Browse, search, sort, preview, delete selected or all images, and recover missing project images.
- Use Ctrl to select individual images or Shift to select a range in visible order. The selected count determines batch deletion, selected-image ZIP export, and selected ROI export.
- Resize image-list columns and drag the workspace dividers to adjust panel widths. Column widths are kept per page for the current session. Use the horizontal scrollbar when columns overflow. The Images, Annotation, and Complete and Export lists also support Shift + mouse wheel for horizontal scrolling. Clicking or double-clicking empty list space preserves the selection.
- In the shared Images, Annotation, and Complete and Export list, column resizing stops at DPI-scaled minimum widths, and the rightmost column fills unused space while dragging. All four workflow tabs provide hover feedback while keeping the current page identifiable.
- Create multiple isolated CLA, OBD, and SEG annotation sets from one dialog, then switch annotation sets from either the annotation or dataset page.
- View and sort each image by its present annotation classes and annotation count.
- Annotate CLA labels, OBD rectangles, and SEG rectangles, ellipses, polygons, brush strokes, lines, and local erasing. Start drawing inside the image. An in-progress gesture is clamped at the image edge, and the canvas thumbnail stays hidden until the pencil annotation is completed or canceled. A closed brush loop fills uncovered pixels without removing existing same-class annotations.
- Before a SEG pencil (P) region is closed, undo each released pencil stroke independently; redo is unavailable during this stage. After closure, the whole annotation is one Undo/Redo action. Each brush (B) release still completes an annotation immediately. CLA assignment, replacement, and clearing never add Undo or Redo actions.
- Apply a CLA class to all selected images. Batch processing continues after an image fails and reports the affected images and reasons.
- Run image, folder, and JSON imports and all three export types through one project queue, in submission order. The queue shows progress, a spinner for running jobs, and expandable warning or error details. Closing the main window prompts for confirmation, with a separate prompt to cancel active jobs if needed.
- Show the minus cursor hint for SEG erase tools; OBD rectangle drawing does not show it when Ctrl is held.
- Inspect every selected OBD or SEG region with its bounding rectangle and eight resize handles.
- Assign new classes distinct random RGB colors; stored and exported colors use normalized `rgba(R, G, B, 1)` values and identify user-selected colors with `-custom`.
- Adjust brush width and annotation opacity with synchronized numeric and slider controls. Annotation and eraser previews use the label color at a fixed 40% opacity.
- The opacity input displays `%` outside its border. Annotation visibility and alignment-guide controls have adjacent text labels; the guide tooltip describes the action for its current state.
- Keep the zoom and view position when switching between images with the same pixel dimensions. The assigned CLA label stays at the top left of the canvas while annotations are visible. Toggle horizontal and vertical alignment guides when using OBD or SEG drawing and erasing tools.
- Assign images to `train`, `test`, unassigned, or `not_used`; use stratified automatic splitting and Retest management.
- Import into the selected annotation set through a JSON preflight dialog that previews classes and SET values, checks the annotation-set type, and requires consent for unknown fields. Matching uses exact, case-sensitive display filenames. CLASS supports add-to-empty and replace for all types, with append also available for OBD and SEG. SET supports add-to-empty and replace. Add-to-empty SET requires Unassigned with Retest off. Images with mismatched dimensions are skipped, invalid SET values leave the existing status and Retest unchanged, and invalid annotations are skipped individually. Valid data is imported in one transaction, with warnings shown on the completed job card. JSON import leaves Undo/Redo history unchanged.
- Export the current annotation set as JSON or export selected or all available full images in a flat ZIP. For OBD and SEG, a separate classified ROI ZIP contains one original-resolution PNG crop per object or region, organized by class. Each crop includes all source pixels inside the annotation's bounding rectangle, including pixels outside a SEG outline. Missing images are skipped. If some crops fail but others succeed, the job keeps the successful crops and reports the failures. Folder names adjusted for safe, unique extraction are reported in the same job details.
- Keep local database backups and daily diagnostic logs; restore a project safely after a failed replacement.
- Run entirely offline from a portable x64 ZIP, with the main window maximized at startup. Choose from three appearance themes and consult the shortcut list from the Help menu.

## Requirements

- Windows 10 or Windows 11 x64
- .NET Framework 4.7.2 runtime
- A local fixed drive for projects; network, removable, NAS, and cloud-synced locations are intentionally rejected

## Quick start

1. Extract the entire portable ZIP into a folder and run `NeuroAnnotator.exe`. Keep the accompanying libraries beside the executable. Choose an appearance theme on first launch. You can change it later with the appearance settings button. The confirmed theme is saved for the current Windows user.
2. Create or open a `.na` project from the Project menu. On the Images page, import files or a folder and check progress in the work queue. For an older `.neurocle` project, see the conversion notes below.
3. On the Annotation page, create or select a CLA, OBD, or SEG set, then select an image and a class to start annotating. Use the Dataset Assignment page to assign splits and manage Retest.
4. On the Complete and Export page, choose annotation JSON, full-image ZIP, or classified ROI ZIP for an OBD/SEG set. For ZIP exports, choose selected images or all available images. The all-images option also includes images hidden by the current search. Check the work queue for the output and any warnings.

## Project files and settings

New projects and Save As default to `.na`. Opening a legacy `.neurocle` project asks for confirmation before renaming the database to the same basename with `.na` in its original folder. Canceling leaves the file unchanged and ends that open request. An existing same-name `.na` file is not overwritten.

Keep the project database together with its matching `<project>.images` and `<project>.backups` folders when moving or backing up a project. Conversion reuses these folders. Backup lists accept both `.na` and `.neurocle` database backups; backups for `.na` projects use `.na`. Database backups do not include the managed image files.

Appearance preferences are saved in `%LOCALAPPDATA%\NeuroAnnotator\appearance.txt`. If the new preference file is absent, the application reads the previous `%LOCALAPPDATA%\Neurocle\appearance.txt` preference. Confirmed changes are saved to the new location.

Switching to a different project clears the previous image search. Background imports and backup restoration in the same project preserve the search, so imported images may be hidden by it. Clear the search or use the completed import card's view action to find that batch's remaining images.

## Build and test

For a source build, install Visual Studio 2022 with the .NET desktop development workload and the .NET Framework 4.7.2 targeting pack. If the clone was made without Git LFS assets, run `git lfs pull` to retrieve the repository's sample images. Open `Neurocle.sln`, or run the following from the repository root in Developer PowerShell for Visual Studio:

```powershell
$vsWhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vstest = & $vsWhere -latest -products * -find 'Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe' | Select-Object -First 1
if (-not $vstest) { throw 'VSTest console was not found.' }
msbuild Neurocle.sln -restore -m -p:Configuration=Release -p:Platform=x64
if ($LASTEXITCODE -ne 0) { throw 'Release x64 build failed.' }
& $vstest 'tests\Neurocle.Tests\bin\x64\Release\Neurocle.Tests.dll' /Platform:x64 '/TestCaseFilter:TestCategory!=ManualPerformance'
```

GitHub Actions builds Release x64, runs the non-manual MSTest suite, and packages and verifies the portable runtime on `windows-2022`. Omit the test filter to include the manual performance tests.

## Portable release

The application output is located at `src\Neurocle.WinForms\bin\x64\Release`. Create a portable archive with:

```powershell
New-Item -ItemType Directory -Force -Path artifacts | Out-Null
Compress-Archive -Path .\src\Neurocle.WinForms\bin\x64\Release\* -DestinationPath .\artifacts\NeuroAnnotator-win-x64.zip -Force
```

Extract the ZIP and launch `NeuroAnnotator.exe`. The archive includes the x64 SQLite native library and `THIRD-PARTY-NOTICES.md`.

The current GitHub Actions download artifact is still named `Neurocle-win-x64` and contains `Neurocle-win-x64.zip`; its application entry point is `NeuroAnnotator.exe`. The command above uses the new product name for a locally created archive.

## Anonymous acceptance assets

Do not use private datasets for release acceptance. Create three small synthetic PNG files instead:

```powershell
& .\tools\New-AcceptanceAssets.ps1 -OutputDirectory .\artifacts\acceptance\images
```

See [the release-candidate acceptance guide](docs/acceptance/release-candidate.md) for the full repeatable checklist.

## Documentation

- [Domain context](CONTEXT.md)
- [Product specification](docs/specs/ai-labeling-tool.md)
- [Annotation workflow and image import update specification](docs/specs/annotation-workflow-import-update.md)
- [Annotation workspace and classified ROI export specification](https://github.com/scliu0526/NeuroAnnotator/issues/186)
- [NeuroAnnotator rename and workspace fixes specification](docs/specs/neuroannotator-workspace-fixes.md)
- [NeuroAnnotator rename and workspace fixes implementation plan](docs/plans/neuroannotator-workspace-fixes.md)
- [Implementation plan](docs/plans/implementation-plan.md)
- [Test and acceptance plan](docs/plans/test-and-acceptance-plan.md)
- [Architecture decisions](docs/adr/)
- [Third-party notices](licenses/THIRD-PARTY-NOTICES.md)

## License notices

The third-party runtime notices are available in [licenses/THIRD-PARTY-NOTICES.md](licenses/THIRD-PARTY-NOTICES.md) and are included in portable releases.
