# Disc Image Studio User Manual

[简体中文](USER-MANUAL.md) · **English** · [Project home](../README.en.md)

WPF **11.2.6** · WinUI **10.1.28** · Classic **1.0.4**　|　Windows x64

[Editions](#editions) · [First burn](#start) · [Modes](#modes) · [Calibration](#cal) · [Design](#design) · [Standard burns](#regular) · [CD Extra](#82-cd-extra) · [Export](#export) · [Import](#import) · [Burn and verify](#burn) · [Lighting](#light) · [Projects and settings](#files) · [FAQ](#faq)

For a playable music CD with color artwork, [check your calibration](#cal) first, then follow [CD Extra](#82-cd-extra). If you already have a finished artwork track or package, [import it](#import) directly from **Home → Burn**.

> [!CAUTION]
> **Play only the music tracks.** An artwork WAV contains encoded patterns that can produce loud noise. Turn off AutoPlay. Never audition an artwork track or force a player to extract it for listening. Do not recompress, resample, normalize, fade or change the spacing of encoded tracks.

<a id="editions"></a>
## 1. Choose and install an edition

| Edition | Interface and typical use | Runtime |
| --- | --- | --- |
| WPF 11.2.6 | .NET WPF with editing panels and a step bar. Used for the main illustrations here | Bundled .NET |
| WinUI 10.1.28 | Native WinUI 3 controls for users who prefer Windows navigation. Select pages by name and scroll the side panels independently | Bundled .NET plus Windows App Runtime 2.7 x64 |
| Classic 1.0.4 | Traditional WPF layout. Design, Export and Burn appear together in the sidebar, with Preview listed separately | Bundled .NET, no Windows App Runtime required |

Use x64 Windows 10 version 2004 (build 19041) or later, or Windows 11. All editions use the same artwork and recording algorithms. The interface does not imply a speed, image quality or hardware compatibility ranking. Offline generation needs no recorder. Writing requires a recorder recognized by Windows that supports the selected medium and mode.

If you have the installer, run Setup, check the destination and shortcuts, then choose Install. For a portable copy, extract the entire archive to a writable folder. Run DiscImageStudio.exe or DiscImageStudio.WinUI.exe for WinUI. Check the version in **Settings → About**. Choose English under **General → Language** and save. These builds are not offered for download here.

<details><summary>Classic and WinUI navigation</summary>

In Classic, CD Extra and Color Burning sit above the track list on the left. Scroll down for CD-TEXT.

![Classic design workspace](images/manual/en-classic.png)

In WinUI, **Burn → Content to write** shows the active source with the two source buttons side by side. The [WinUI layout reference in Chinese](images/manual/zh-winui.png) shows a sample package from offline testing. Its device panel is not a certification of compatibility.

</details>

<a id="start"></a>
## 2. Make your first disc

> [!WARNING]
> Recording is experimental. Start with expendable media. Back up files, connect power and prevent sleep. Erasing, formatting or overwriting a disc destroys its existing contents.

1. Launch the app and check the edition. Home offers **New project**, **Open project** and **Burn**.
2. Connect the recorder. Open **Burn**, click **Refresh** beside **Recorder** and check the model. You can still design and export without a recorder.
3. Insert a blank CD-R for this exercise. Click **Read disc** and check the medium and speeds. Leave writing until step 13.
4. Return Home. Choose CD, DVD or single-layer Blu-ray to match the disc. Identify a suitable preset for your disc and drive.
5. Reuse a proven preset or [calibrate](#cal) on a separate test disc. Save the preset and insert a fresh disc from the same batch.
6. In **New project**, select the disc type and preset, enter a name and save location and click **Create project**. Design opens.
7. Click **Import images**. A layer appears on the left and the original image appears in the center.
8. Drag the layer and adjust rotation and scale until the subject fits in the bright area.
9. Check the radii in **Project settings**. In **Tone**, adjust brightness and contrast while watching the thumbnail. Compare with the defaults.
10. Open **Preview → Design projection** to check orientation, the hole and the outer edge. Return to Design for corrections.
11. For a monochrome test CD leave CD Extra and Color Burning off and the disc folder empty. For other jobs, use the [mode table](#modes) and preview again.
12. **Burn → Content to write** should identify the current project. Read the disc again and check mode, space, speed and warnings. For CD Extra also run **Check blank disc (no writing)**.
13. Choose the applicable [verification options](#burn), tick **I have inserted the disc I want to burn** and click **Start streaming burn**. Review the confirmation before proceeding.
14. Watch **Task details**. Wait for finalization and any verification, check both outcomes separately and inspect the disc.
15. Press Ctrl+S to save. Use **Export** to keep [ready-to-write files](#export) for another burn. You can save before writing, too.

![Home actions](images/manual/en-home.png)
![Choose the disc type and geometry. The example values are not recommendations.](images/manual/en-create.png)

<a id="modes"></a>
## 3. Recording modes

✓ Supported · ✗ Unsupported · △ Conditional · — Not applicable · Pending means evidence is incomplete. Music means playable tracks. Files means ordinary attachments. △ under calibration means the geometry or preset must match, but a known good preset avoids another calibration. Verify means **on-disc artwork verification** in the app, distinct from reading an output file.

| Mode | Media | Music | Files | Color | RAW 96 required | Calibration | Test write | Resume | Verify | Offline export | Experimental status and limits |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Monochrome CD | CD-R/RW | ✗ | ✗ | ✗ | ✗ | △ | ✗ | ✗ | ✗ | ✓ | Experimental writing, CD-DA |
| Color CD | Matching CD-R/RW | ✗ | ✗ | ✓ | ✗ | △ | ✗ | ✗ | ✗ | ✓ | Experimental RGBK, check ATIP |
| Data CD with monochrome art | CD-R/RW | ✗ | ✓ | ✗ | ✗ | △ | ✗ | ✗ | ✗ | ✓ | Experimental writing, Mode 1 |
| Ordinary data CD with color art | Unsupported | — | ✗ | — | — | — | — | — | — | ✗ | Use a color-capable data medium below |
| Standard CD Extra | Blank CD-R or erased CD-RW | ✓ | ✓ | ✗ | ✗ | △ | △ | △ | ✓ | ✓ | Experimental multisession, artwork resume only |
| Color CD Extra | Blank CD-R | ✓ | ✗ | ✓ | ✓ | △ | ✗ | ✗ | ✓ | ✓ | Experimental RAW 96, compatible drive required |
| Monochrome DVD | DVD±R/±RW | ✗ | ✓ | ✗ | ✗ | △ | ✗ | ✗ | ✗ | ✓ | Experimental writing, optional full erase |
| Color DVD with or without files | DVD-R/-RW | ✗ | ✓ | ✓ | ✗ | △ | ✗ | ✗ | ✗ | ✓ | Experimental RGBK, match type and capacity |
| Monochrome Blu-ray | Single-layer BD-R/RE | ✗ | ✓ | ✗ | ✗ | △ | ✗ | ✗ | ✗ | △ | Experimental writing, finished images for BD-R only |
| Diffraction color Blu-ray with or without files | Single-layer BD-R, physical color BD-RE pending | ✗ | ✓ | ✓ | ✗ | △ | ✗ | ✗ | ✗ | △ | Experimental diffraction, finished images for BD-R only |

<a id="cal"></a>
## 4. Calibrate and reuse a preset

Discs of the same nominal capacity may have different starting positions, radii and track pitch. Check the preset if artwork rotates, bends or runs off the edge. Record the drive, firmware, speed, media model, batch and usable sectors. Test again if any changes. Measurements from another setup are not universal defaults.

![Calibration stages, target parameters and photo area](images/manual/en-calibration.png)

1. Open **Calibrate**, choose a stage, medium and the closest preset. Check total and usable sectors. Click **Create target from parameters**.
2. Generate the target track or image, or stream it to a test disc from the calibration burn page. Keep its `.calibration.json`. A diagram PNG is for viewing only.
3. Photograph the data side straight on or scan it. Include the entire outer edge and center hole. Open that disc’s record, choose **Import disc photo** and set **Disc size**.
4. Place the control points on the **physical rim and hole**, avoiding the clear ring and the written boundary. Click **Calculate rectification**, check alignment and confirm.
5. Mark the features below. Zoom with the wheel, pan by right-dragging, drag points to correct them and press Delete to remove a point. Click **Solve parameters** and compare the predicted curves with the photograph.
6. When the fit is good, click **Apply calibration**, then **Save calibration session** to retain the photo and points. Click **Save as preset** and select it in a new project or **Project settings**. Use the updated values for the next target. Keep each disc with its own record.

| Stage | Points to mark | If the fit is poor |
| --- | --- | --- |
| Coarse calibration | Mark the six edges of the three wide bands along one radius | Relight and photograph indistinct edges again |
| Boundary calibration | Trace sections of the light/dark boundary | Check that the points follow the same edge |
| Fine calibration | Trace a thin cross arm from inside out, optionally fitting cubic pitch | Use a clearer region if the stripes have no unique match |

**Monochrome and RGBK**　Check geometry with the monochrome target first. For color CDs, check the measured preset, ATIP and capacity. Encoding compensates for interleaving delay and applies any artwork start correction in the preset. For color CD Extra check RGBK calibration, delay and radii before writing. If geometry is unsupported, review Project settings. Brightness cannot correct geometry. There is no separate screen color calibration step. Compare test discs from the same batch under fixed lighting.

[Calibration principles](CALIBRATION.en.md) · [Worked DVD photo example](CALIBRATION_TUTORIAL.en.md) (measurements apply to that sample only)

<a id="design"></a>
## 5. Design, tone and preview

![A color original with a monochrome tone thumbnail](images/manual/en-design.png)

- **Layers** — Use **Import images** or drop PNG, JPEG, BMP, TIFF, GIF, WebP or SVG files. SVG is limited to 32 MiB and complex filters or masks may be simplified. Each image becomes a layer. Click the layer or artwork to select it. Toggle the eye to hide it. Check the selection before deleting.
- **Properties** — Drag the image or enter X, Y, rotation and scale. In the WPF layouts, use the arrow keys to nudge and Shift to snap rotation to right angles. The wheel zooms the view, middle-drag pans and double-clicking empty space fits the view. Change layer scale to resize the printed subject.
- **Geometry** — **Project settings** uses inner and outer **radii** in mm. Halve measured diameters. Match sector counts and pitch coefficients to the calibration record. Enlarging the outer radius cannot add capacity.
- **Tone** — Adjust brightness, contrast and then Gamma for midtones. More dithering represents gray through dot density. Compare 2 and 4 gray levels for monochrome CDs. Use sRGB linearization or Blu-ray 3T/6T inversion where available. **Reset defaults** restores the starting values.

| View | What to check |
| --- | --- |
| Center canvas | Original colors and layers remain editable. Bright areas accept artwork. The translucent dark mask covers excluded regions. You can move content outside the rim and recover content under the center. Music and the session gap expand the masked area. |
| Tone thumbnail on the right | Processed monochrome tones or simulated RGBK colors. Allow it to refresh after switching modes. Edit position on the canvas. |
| Preview page | **Design projection** shows the layout and regions. **Output readback** reads a supported finished image or track. Match inverse interleaving to the original setting. Neither confirms that a physical write succeeded. |

![Music, session gap and artwork in Preview](images/manual/en-preview.png)

<a id="regular"></a>
## 6. Standard artwork and disc files

- **CD artwork** — Turn off CD Extra and leave the disc folder empty. Leave **Color Burning** off for monochrome or select it to see RGBK in the thumbnail. Both use a CD-DA artwork track without RAW 96.
- **Data CD** — Browse for a folder under **Disc files**. Use monochrome Mode 1. Choose the inner or outer ring under **File placement**. For outer placement, leave space near the rim if needed. Blue includes filesystem overhead. Data CDs do not carry CD-TEXT.
- **DVD and Blu-ray** — Choose disc files as needed. Check **Color artwork (experimental)** and media guidance in Export or Burn. Color DVD requires matching minus media. The three experimental DVD compatibility settings can change texture, so test each separately. Blu-ray is limited to single-layer 25 GB media. Use sequential BD-R for finished images. BD-RE must be generated from a project with a verifiable layout free of spare areas.

![Ordinary color CD with CD Extra off](images/manual/en-rgb.png)

<a id="82-cd-extra"></a>
## 7. CD Extra music discs

1. **Create the design.** Create or open a CD project, import artwork, position it and adjust Tone. Save a copy.
2. **Enable CD Extra** on the left in Design. The music controls appear. Turning it off keeps the playlist but excludes it from ordinary burns. Standard mode can include monochrome artwork and files in the outer region.
3. **Add music.** Drop files or click **Add music…**. Choose up to 98 WAV, MP3, FLAC, M4A, AAC or WMA files. Move rows with the arrows, remove individual entries, clear the list or use **Sort by file name**. Verify the final order.
4. **Set CD-TEXT** using the [steps below](#text). Check and save it.
5. **Choose color.** Select **Color Burning** beside CD Extra for RAW 96. Clear the disc folder first. Turn color off to keep attachments. The ordinary CD checkbox with the same name does not create a music session.
6. **Preview.** Compare the playlist, area chart and Preview. More music pushes artwork outward. Move the subject out of the masked area or shorten the playlist. Recheck capacity.
7. **Write now or save for later.** Go directly to **Burn** and confirm the current project. **No prior export is needed.** Alternatively choose **Export → Export package…**, retain the whole folder and [import it later](#import).

![Color CD Extra controls, mask and tone](images/manual/en-cdextra-design.png)
![Scroll down to check order, pauses, duration and area](images/manual/en-cdextra-music.png)

**Timing and missing files**　There is no pause before track one. From track two, enter 0–60 seconds. The default is about two seconds. **No pauses** and **All 2 s** apply across the list. Custom gaps require SAO. Tracks shorter than four seconds are padded with silence. ≈ means an estimate from headers or metadata. Conversion and recalculation with actual lengths, gaps and session overhead occur before export or writing. Double-click a missing title or select it and press Enter to locate the file. Cancel keeps the original path.

<a id="text"></a>
### CD-TEXT and the US Apple Music catalog

1. Enable **Write CD-TEXT**. Enter the album title and artist, then each track title and artist. Alternatively use **Read from tags** before editing. Save manual changes before reloading tags.
2. Click **Find album online…**, enter the album or artist and click **Search…**. Review the text to be sent. Cancel to stop this request.
3. The app searches the US Apple Music catalog through `itunes.apple.com` and fetches tracks by the selected album ID. Audio, pictures, paths and project files stay local. Results are not automatically translated.
4. Check the edition, order and count. If counts differ, only the first matching number of rows are paired by position. Untick mismatched fields and check whether track artists will be replaced. Click **Fill in the ticked items**. Save with Ctrl+S. The original audio tags remain unchanged.
5. Review length and encoding warnings. Latin and Japanese MS-JIS support varies by player. Try English or romanized text. Writing CD-TEXT requires SAO. If standard mode asks to omit text, proceed only if that is acceptable.

![Album and track fields](images/manual/en-cdextra-cdtext.png)
![US catalog search and comparison pane before a query](images/manual/en-cdextra-us-apple.png)

### How color CD Extra works

> [!IMPORTANT]
> Session one contains standard music tracks and enabled CD-TEXT. Session two starts at the position reported by the drive and uses RAW 96 for the RGBK picture data track. It has no ordinary filesystem. Never extract or play it as music. Use a suitable blank CD-R and a recorder that supports the required mode. An unsupported drive stops the job without automatic fallback.

> [!WARNING]
> This feature is experimental. Color casts remain possible. Media, batch, recorder, firmware, speed, lighting and viewing angle affect the result. Some players may mishandle multiple sessions or text. Use a calibrated combination. Attachments, test writes and resume are unavailable. Verification cannot establish color accuracy.

![Current project, RAW 96 details and verification option](images/manual/en-cdextra-burn.png)

<a id="export"></a>
## 8. Export and archive

Export uses the project composite. Check the destination, free disk space and medium before generating. Use **Open output folder** or **Preview output** afterward. Keep matching metadata. Geometry, tone and media constraints are fixed at generation time. Regenerate from the project for incompatible media.

![Track output, interleaving and CUE](images/manual/en-export.png)
![Exporting a color CD Extra package](images/manual/en-cdextra-export.png)

| Choice | Output | Use without the project and reimport |
| --- | --- | --- |
| Monochrome CD, **Generate track** | Encoded `.wav` or big-endian PCM `.raw`. Usually leave CD-DA delay interleaving on and export a CUE | Yes. Keep matching `.wav.json`, `.cue` and any `.cdt` text file |
| Ordinary RGBK, **Generate color track** | Encoded `.wav` only | Yes. Retain metadata and match the original media. Tone processing is not repeated |
| Data CD, DVD or Blu-ray, **Generate image** or **Generate color image** | Encoded `.iso` and `.iso.json` with selected files. A color DVD without files may be a raw sector image | Yes. Keep metadata. Some images cannot be mounted. Finished Blu-ray images require BD-R |
| Standard CD Extra, **Export package…** | A new folder with `package.cdextra.json`, composite, ordered WAVs, text and any attachments | The complete folder is portable. Session two is generated at the actual start address. The manifest alone is insufficient |
| Color CD Extra, **Export package…** | Music and artwork plus an `artwork.rgbk` master that can approach 850 MB. No attachments | Keep the entire folder with its calibration. Writing still needs the actual start and a compatible device |
| Standard CD Extra session-two `.iso` | Artwork session only. Advanced users can supply the measured start LBA or leave it blank for an estimate | No music. Cannot be replayed as an ordinary image. A wrong start may rotate artwork or make files unreadable |
| **Preview → Export preview** and calibration diagrams | Standalone `.png` images that can also be imported as artwork | No recording data. A `.calibration.json` record retains measurements and cannot be burned alone |

> [!CAUTION]
> Music WAVs belong in **Design → Add music…**. Use **Burn → Import burn files…** for an **encoded artwork WAV**. Never play a file to identify it. Cancel if its origin is uncertain.

<a id="import"></a>
## 9. Import finished files

1. Select **Burn** on Home, or open **Burn → Content to write → Import burn files…** in a project.
2. For ordinary artwork, choose the finished WAV, RAW, CUE/BIN or ISO. For either package type select only `package.cdextra.json` in the complete folder. Do not burn individual music files, the master or the second session separately.
3. Check the source label, filename, mode, sectors, capacity and medium. Confirm an undocumented track only if you know it contains finished artwork. Select the correct medium when prompted for a generic image. Older packages without the color flag or calibration load as standard.
4. An external source is used only for writing. It leaves the project name, layers, music, saved or unsaved state and recent projects unchanged. Switching pages retains it. Switching projects clears it. Cancellation, failure or a running task leaves the previous selection in place.
5. **Use current project** releases the external reference. Without an open project it returns to Home. Reimport if the source or a companion file changes.

![External WAV, sectors and source controls](images/manual/en-burn.png)
![External color package, tracks and sessions](images/manual/en-cdextra-package.png)

<details><summary>Legacy tracks, CUE/BIN and ISO requirements</summary>

- WAV must contain 44.1 kHz, 16-bit stereo PCM in whole sectors. Legacy RAW means cdrecord big-endian PCM. It is unrelated to RAW 96.
- A CUE must reference one track numbered 01 in the same folder, with INDEX 01 at 00:00:00. Confirm little-endian PCM for BINARY AUDIO. MODE1/2048 requires a CUE. A standalone BIN must be verifiable sector by sector as standard unscrambled MODE1/2352. Multi-track CUE sheets are unsupported.
- Generic CD/DVD images require valid ISO 9660. Blu-ray must pass UDF and alignment checks. Keep the matching `.iso.json` or calibration record for artwork without a recognizable filesystem. Renaming a file cannot fix its structure.

</details>

<a id="burn"></a>
## 10. Burn, verify and recover

1. Check **Content to write**. The mode follows the project or external source. Return to the project before editing. Click **Refresh** after changing drives and **Read disc** after changing media. Check drive information and disc status. Select a listed **Write speed** matching your tests, or start with the automatic lowest speed.
2. Write-once media must be blank. Erase CD-RW first. Continue with previously written DVD±RW only if a complete erase is acceptable. Never experiment on a disc containing important files.
3. For CD Extra use **Check blank disc (no writing)**. Standard mode offers **Test write (the disc is not changed)** on compatible drives. A test skips finalization, verification and CD-TEXT writing. Clear it before a real burn. A real write is unsafe as a substitute for a rejected test.
4. Choose verification below. Optionally select **Eject disc after burning**. Confirm the disc and click **Start streaming burn**. Check the device, order, mode and range before accepting. Interruptions, power loss or sleep may ruin the disc.
5. Watch **Task details** at the bottom. Automatic ejection applies to successful real writes only. For CD Extra, review **History logs…**. Data verification cannot assess appearance or playback compatibility.

| CD Extra | Read the picture back and verify it after burning (slower) off | On |
| --- | --- | --- |
| Standard | Skip artwork verification after finalization | Read the entire artwork track |
| Color RAW 96 | Sample 180 sectors after finalization | Check the main channel and Q subchannel throughout |

![Standard CD Extra test write, verification, recovery and logs](images/manual/en-check.png)

**Standard CD Extra only.** If artwork writing stopped and left a valid checkpoint, insert the same disc, click **Resume or verify picture…**, choose the matching record and review the prompt. A finalized disc can only be verified. A missing or deleted checkpoint or a failure in the music session cannot be recovered this way.

<a id="light"></a>
## 11. View and photograph color artwork

![The built-in CD lighting diagram, not a photograph](images/manual/en-guide.png)

1. Select **View lighting diagram** in color mode. Place the disc data side up. Look straight down at the observation point or place the camera above it. Use a small white light and minimize reflections from other light sources.
2. Viewed from above, offset the light along the **tangent** to the track at that point. Measure the angle from the surface normal. Start near 20° for CD, 23.6° for DVD and 37° for Blu-ray. For example, a light 30 cm above a CD is offset by about 10.9 cm. Follow the diagram for your medium.
3. Keep the light and viewpoint fixed and rotate the disc slowly. Then fine-tune distance, tilt and viewpoint. Lighting directly along the viewing axis may hide the colors.
4. Steady the camera, focus on the data surface, lock white balance and exposure and avoid clipped highlights. Compare discs at the same lamp and camera positions. Keep an unenhanced original for feedback.

The tracks and recorded textures diffract different wavelengths in different directions. Rotating the disc changes which colors reach the lens. A screen simulation cannot reproduce the exact material, recording conditions and reflections.

<a id="files"></a>
## 12. Projects, settings and cleanup

Ctrl+S saves and Ctrl+Shift+S saves a copy. Format 6 `.discproj` files embed images, including hidden layers. Check hidden content before sharing. Keep music, disc files and external calibration records separately. Open formats 1–5 while original images are accessible and save a new copy after checking layers. Never edit the format number by hand. Removing a recent entry leaves the project file intact.

**Settings → Storage** changes project and cache locations and opens the app data folder. Old caches do not migrate automatically. **Clean up** separates preview and music conversion caches, logs, checkpoints and packages. Back up needed packages and checkpoints first. Close the app before uninstalling through Windows. Choose **Keep my data** to retain projects. Review the file list before deleting any data.

<a id="faq"></a>
## 13. FAQ and known limitations

| Question | First check |
| --- | --- |
| 01 Recorder missing? | Check that Windows recognizes a writer. Reconnect, click Refresh and inspect the drive information. |
| 02 No speeds listed? | Insert matching media and click Read disc. Record the model, firmware and medium if no speed appears. Do not guess a speed. |
| 03 Insufficient space? | Compare writable and required sectors. Reduce files, music or gaps. An external file must fit in full. |
| 04 RAW 96 unsupported? | Stop. Change drives or turn color off in Design and export a new standard package. |
| 05 Color disabled? | Wait for active tasks. Check media, radii, pitch, sectors and conflicting files. For DVD check matching minus media. |
| 06 Why no files on color CD Extra? | Session two has no filesystem. Choose standard mode for attachments. |
| 07 No test write? | Only standard CD Extra offers it. Check Test Write and SAO support. |
| 08 Cannot resume? | Only a standard artwork interruption qualifies. Check for the original disc and matching checkpoint. |
| 09 Less artwork after adding music? | Music, gaps and session overhead use the inner area. Check the chart and adjust the layout. |
| 10 Canvas and thumbnail differ? | The canvas retains original colors. The thumbnail applies tone and encoding. |
| 11 Color cast? | Fix the lighting, compare batches, speeds and recorders one at a time and check the preset. Color shifts may persist. |
| 12 No visible color? | Check the mode and use a small white light angled along the [tangent](#light). |
| 13 Visible only at certain angles? | Diffraction changes with position. Hold the light still and rotate the disc. |
| 14 CD-TEXT missing on a player? | Check whether writing was enabled or skipped, the text result in the log and player character support. |
| 15 Music file moved? | Double-click the missing row or press Enter, locate the correct file and save. |
| 16 Reuse a track? | Choose Import burn files… and select the finished WAV or its adjacent CUE. Keep metadata. |
| 17 Package will not load? | Restore the complete folder and select the manifest. Do not select an individual WAV. |
| 18 Which source is active? | Check Content to write. Use current project releases the external source. |
| 19 Why never play an artwork track? | The audio container holds texture data that can produce loud noise. |
| 20 Verification failed? | Save finalization status, failing sectors and logs. Never rewrite a finalized disc. A standard checkpoint can allow read-only verification. RAW 96 cannot resume. |
| 21 How do I report an issue? | Contact the maintainer through an available project feedback channel. Include edition, OS, drive and firmware, batch, speed, mode, source, steps, exact error and redacted logs. |

Under app data, CD Extra logs are in `CDExtra/Logs` and checkpoints in `CDExtra/Recovery`. Remove usernames, paths, serial numbers and private track names. Do not publish projects, audio or calibration files.

**Validation scope**　All three builds have offline stream and simulated-drive regression coverage. Examples use test artwork and silent tracks. Diagrams and previews are not evidence of a successful burn. Physical color, particular drives and players, live catalog availability and field recovery still require real-world checks.

[Back to editions](#editions) · [简体中文](USER-MANUAL.md)
