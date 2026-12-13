# Disc Image Studio 用户手册 / User Manual

适用版本 / Applies to: WPF 版 11.1.7 · WinUI 版 10.1.18（功能相同，外观不同 / same functions, different look）

本手册每一节先中文、后英文，两部分内容相同。括号或表格里的名称是界面上显示的原文。

Each section gives the Chinese text first and the English text second; both say the same thing. Names in quotation marks or tables are the exact names shown on screen.

---

## 1. 简介 / About

### 中文

Disc Image Studio 是一个 Windows 程序，用来在 CD、DVD 和单层蓝光盘的**数据面**上刻出肉眼可见的图案。它把图片转换成一种特殊的数据，刻录机按普通方式把这些数据写进盘里，写完后盘面上就能看到图案。

本手册对应的是分支 NCC-1701-A/DiscImageStudio。它在原项目的基础上补全了同一张盘的音乐部分：

- **CD Extra**：音乐写在内圈，CD 机只播放音乐；图案写在外圈。
- **CD-TEXT**：把专辑名、艺术家和每首曲名写进盘里，支持的 CD 机和播放软件可以显示。
- **联网查专辑**、**曲间停顿**、**断点续写**、**设置里的清理页**，以及可选安装位置的安装程序。

实际能看到的效果取决于盘片、刻录机、固件和写入方式。程序内的刻录功能属于实验性功能，请只用可以报废的测试盘。

### English

Disc Image Studio is a Windows app that draws a picture you can see with the naked eye on the **data side** of CDs, DVDs and single-layer Blu-ray discs. It converts a picture into special data; a recorder writes that data in the ordinary way, and the picture then shows on the disc surface.

This manual covers the fork NCC-1701-A/DiscImageStudio. On top of the original project it completes the music side of the same disc:

- **CD Extra**: music on the inner rings, which is all a CD player plays; the picture on the outer rings.
- **CD-TEXT**: the album title, artist and every track title are written to the disc and shown by players that support it.
- **Online album lookup**, **track gaps**, **resuming an interrupted burn**, a **Clean up page in Settings**, and an installer that lets you choose the install folder.

What you actually see depends on the disc, the recorder, its firmware and the write method. Burning from inside the app is experimental; use only discs you can afford to lose.

---

## 2. 版本、系统要求、安装与卸载 / Editions, requirements, install and uninstall

### 2.1 版本 / Editions

| 版本 / Edition | 界面 / UI | 说明 / Notes |
| --- | --- | --- |
| 11.1.4 | WPF | 稳定版，已在 Windows 11 和真实刻录机上刻盘验证。没有“读回校验可选”等 11.1.5 之后的改动。 / Stable; burn-tested on Windows 11 with a real recorder. Lacks the changes made from 11.1.5 on, such as the optional read-back. |
| 11.1.7 | WPF | 本手册描述的版本。 / The version this manual describes. |
| 10.1.18 | WinUI 3 | 只重写了界面，功能与 11.1.7 相同。 / Only the UI is rewritten; functions match 11.1.7. |

**请注意 / Please note:** 11.1.5 及之后的 WPF 版、10.1.15 及之后的 WinUI 版通过了自动测试，但**还没有在真实刻录机上重新刻盘验证**。想用验证过的版本，请装 11.1.4。

WPF 11.1.5 and later and WinUI 10.1.15 and later pass the automated tests but **have not yet been burn-tested again on real hardware**. If you want the verified version, install 11.1.4.

### 2.2 系统要求 / Requirements

#### 中文

- Windows 10（2004，内部版本 19041）或更新版本，或 Windows 11；仅支持 x64。
- WinUI 版需要先安装 **Windows App Runtime 2.7（x64）**，可从微软的 Windows App SDK 下载页获取。WPF 版不需要。
- 刻录需要一台 Windows 能识别的刻录机和兼容的盘片。程序不安装驱动或服务，刻录使用 Windows 自带的刻录组件。
- 只生成镜像文件（不刻录）不需要刻录机。
- WPF 版和 WinUI 版可以同时安装，共用设置、工程和缓存。

#### English

- Windows 10 (2004, build 19041) or later, or Windows 11; x64 only.
- The WinUI edition needs **Windows App Runtime 2.7 (x64)** installed first; get it from Microsoft's Windows App SDK downloads page. The WPF edition does not need it.
- Burning needs a recorder that Windows recognises and compatible discs. The app installs no drivers or services; it burns through the recording component built into Windows.
- Generating image files only (no burning) needs no recorder.
- The WPF and WinUI editions can be installed side by side and share settings, projects and caches.

### 2.3 安装 / Installing

#### 中文

![安装程序（图为 WinUI 版；WPF 版相同，只是名称不带“(WinUI)”）](images/manual/zh-setup.png)

*安装程序（图为 WinUI 版；WPF 版相同，只是名称不带“(WinUI)”）*

1. 从本分支的 Releases 页面下载安装程序并运行。
2. 窗口里显示“安装位置”。要换位置，点“更改…”，或直接点路径文字，然后选一个本机硬盘上的文件夹。选磁盘根目录（如 `D:\`）时，程序会在其中新建“Disc Image Studio”文件夹。不能装到光驱或网络位置。
3. 需要桌面图标就勾选“创建桌面快捷方式”（会加到这台电脑所有用户的桌面）。
4. 点“安装”。Windows 可能会请求管理员权限。
5. 完成后可以从“开始”菜单（或桌面）打开程序。

升级时沿用上次的安装位置。同一版本已经安装时再次运行安装程序，安装位置不能更改；要换位置，请先卸载再重新安装。

#### English

![The installer (WinUI edition shown; the WPF one is the same without "(WinUI)" in the name)](images/manual/en-setup.png)

*The installer (WinUI edition shown; the WPF one is the same without "(WinUI)" in the name)*

1. Download the installer from this fork's Releases page and run it.
2. The window shows the "Install location". To change it, click "Change…" or click the path itself, then pick a folder on a local hard disk. If you pick the root of a drive (such as `D:\`), a "Disc Image Studio" folder is created in it. Optical drives and network locations are refused.
3. Tick "Create a desktop shortcut" if you want one (it is added to the desktop of every user of this computer).
4. Click "Install". Windows may ask for administrator permission.
5. When it finishes, open the app from the Start menu (or the desktop).

An upgrade keeps the previous install location. If you run the installer again while the same version is installed, the location cannot be changed; to move the app, uninstall it first and install again.

### 2.4 卸载 / Uninstalling

#### 中文

![卸载程序的第一页（图中这台电脑没有安装程序，所以只能清理数据）](images/manual/zh-uninstall.png)

*卸载程序的第一页（图中这台电脑没有安装程序，所以只能清理数据）*

先保存工作并关闭 Disc Image Studio，然后从 Windows 的“设置 → 应用”卸载。卸载程序给出两个选择：

| 选项 | 作用 |
| --- | --- |
| 保留我的数据 | 只卸载程序，保留工程、设置和其他应用数据。 |
| 删除全部数据 | 先按类别列出将要删除的文件，让你检查，再确认卸载。 |

选“删除全部数据”后点“查看文件清单”：

- 文件按类别分组，例如工程文件、软件生成的镜像、CD Extra 刻录包、标定记录、设计页音乐转换缓存、设置、自定义预设、日志、缓存。每组可以整组勾选，也可以展开后逐个勾选。
- “全选”“取消全选”用来快速勾选；“添加工程目录”“添加刻录包”用来加入没被自动找到的文件夹；“保留项”显示不会被删除的内容。
- 用 11.1.4 及之后版本准备或打开过的 CD Extra 刻录包会自动列出。无法确认是本程序生成的文件不会列入删除。
- 勾选“我确认永久删除勾选的文件”后，点“卸载并删除”。

你自己保存到文档目录或其他位置的输出文件，只有在清单里勾选了才会被删除。

#### English

![First page of the uninstaller (no installed app on this computer, so only the data clean-up is offered)](images/manual/en-uninstall.png)

*First page of the uninstaller (no installed app on this computer, so only the data clean-up is offered)*

Save your work and close Disc Image Studio, then uninstall it from Windows "Settings → Apps". The uninstaller offers two choices:

| Option | What it does |
| --- | --- |
| Keep my data | Uninstalls the app only and keeps your projects, settings and other app data. |
| Delete all data | First lists the files to delete by category for you to review, then uninstalls. |

After choosing "Delete all data", click "Review the file list":

- Files are grouped by category, for example project files, images generated by the app, CD Extra packages, calibration records, the design-page music conversion cache, settings, custom presets, logs and cache. Tick a whole group, or expand it and tick single files.
- "Select all" and "Select none" tick quickly; "Add a project folder" and "Add a package" add folders that were not found automatically; "Kept items" shows what will not be deleted.
- CD Extra packages prepared or opened with 11.1.4 or later are listed automatically. Files that cannot be confirmed as made by this app are not listed for deletion.
- Tick "I confirm that the ticked files are deleted permanently", then click "Uninstall and delete".

Output files you saved to Documents or elsewhere are deleted only if you tick them in the list.

### 2.5 界面语言 / Interface language

#### 中文

- **主程序**有自己的语言设置：点右上角的设置按钮（或按 Ctrl+,），在“通用 → 语言”里选“跟随系统”、简体中文、繁體中文、English、日本語、Türkçe、Español 或 Čeština，然后点“保存”。
- **CD Extra 窗口、在线查找专辑信息窗口、安装程序和卸载程序**不看这个设置，只看 Windows 的显示语言：系统首选语言是简体或繁体中文时显示中文，其他语言一律显示英文。

#### English

- The **main app** has its own language setting: click the settings button at the top right (or press Ctrl+,), choose "System", 简体中文, 繁體中文, English, 日本語, Türkçe, Español or Čeština under "General → Language", then click "Save".
- The **CD Extra window, the online album lookup window, the installer and the uninstaller** ignore that setting and follow the Windows display language: Chinese when the preferred display language is Simplified or Traditional Chinese, English for every other language.

---

## 3. 快速上手 / Quick start

### 中文

1. **新建工程。** 在主页点“新建工程”，或在“从模板开始”里点一个模板。选好盘型（CD、DVD 或蓝光）和与你的盘片相符的预设，填写“工程名”和“保存位置”，点“创建工程”。
2. **设计。** 在“设计”页点“导入图片”，或把图片从资源管理器拖进来。在画布上拖动、旋转、缩放图层，在右侧“影调”里调整明暗。完成后点“下一步：预览”。
3. **预览。** “预览”页显示图案投到盘面上的样子。确认后点“下一步：导出”。
4. **导出或刻录，二选一：**
   - **导出**：在“导出”页选“输出文件”的位置，生成镜像或音轨，再用别的刻录软件刻盘。写入文件不会改动盘片。
   - **刻录**：在“刻录”页选刻录机，放入空白盘，勾选“我确认已放入要刻录的盘片”，点“开始流式刻录”，在确认卡片上确认。

第一次建议用可以报废的盘片试刻。图案变形或位置不准时，见第 9 节“标定”。

### English

1. **Create a project.** On the Home page click "New project", or click a template under "Start from a template". Choose the disc type (CD, DVD or Blu-ray) and the preset that matches your disc, fill in "Project name" and "Save location", and click "Create project".
2. **Design.** On the "Design" page click "Import images", or drag pictures in from Explorer. Move, rotate and scale the layers on the canvas, and adjust the tones in the "Tone" panel on the right. Then click "Next: Preview".
3. **Preview.** The "Preview" page shows how the picture lands on the disc. When it looks right, click "Next: Export".
4. **Export or burn, one of the two:**
   - **Export**: on the "Export" page choose where the "Output file" goes and generate the image or track, then burn it with other software. Writing a file does not modify the disc.
   - **Burn**: on the "Burn" page select the recorder, insert a blank disc, tick "I have inserted the disc I want to burn", click "Start streaming burn" and confirm on the card that appears.

Use a disc you can afford to lose for the first try. If the picture comes out bent or misplaced, see section 9, Calibration.

---

## 4. 主页 / Home

### 中文

![主页](images/manual/zh-home.png)

*主页*

| 界面元素 | 作用 |
| --- | --- |
| 新建工程 | 打开新建工程对话框：选盘型、预设，填工程名和保存位置。 |
| 打开工程 | 打开已有的工程文件（`.discproj`）。 |
| 分享设计 | 导入图片后保存工程，发送这一个 `.discproj` 即可。收件人需要 WPF 11.1.9、WinUI 10.1.20 或更高版本。隐藏图层也会保存，音乐、随盘文件和外部标定文件仍需另行提供。 |
| 旧工程与版本提示 | 新版可读取格式 1–5。仅引用路径的旧工程需在原图可读时打开。确认图层齐全后另存为新文件，内嵌图片工程会保存为格式 6。旧版提示“不支持 schemaVersion=6”时，请升级软件。手动修改格式号可能损坏工程。 |
| 返回工程 | 已有工程打开时，回到该工程的设计页。 |
| 从模板开始 | 按某个盘型或预设直接新建。 |
| 最近工程 | 最近打开过的工程。可以“从列表中移除”某一项；“清空”会在确认后移除全部记录，工程文件本身不受影响。 |

**预设**是一组盘片几何参数（内半径、外半径、扇区数、轨距系数）。程序内置了标准盘和若干实测盘片的预设（铼德、威宝、PHILIPS 等品牌的 CD、DVD、蓝光盘）。预设与你的盘片越接近，图案越准。打开工程后，可以在“工程设置”里换用预设或修改参数，也可以用“将此套参数保存为预设”保存自己的参数。内置预设不能删除。

蓝光只支持 25 GB 单层盘。

### English

![Home page](images/manual/en-home.png)

*Home page*

| Element | What it does |
| --- | --- |
| New project | Opens the new-project dialog: choose the disc type and preset, enter the project name and save location. |
| Open project | Opens an existing project file (`.discproj`). |
| Share a design | Save after importing artwork and send the single `.discproj` file. The recipient needs a WPF or WinUI version that supports embedded images. For older projects, open them with the originals available, check all layers and use Save As. Hidden layers are included. Music, disc files and external calibration files must be shared separately. |
| Back to project | When a project is open, returns to its Design page. |
| Start from a template | Creates a project directly from a disc type or a preset. |
| Recent projects | Projects opened recently. "Remove from list" drops one entry; "Clear" removes every entry after a confirmation and leaves the project files alone. |

A **preset** is a set of disc geometry values (inner radius, outer radius, sector count, track-pitch coefficients). The app ships presets for standard discs and for several measured discs (CDs, DVDs and Blu-ray discs from Ritek, Verbatim, PHILIPS and others). The closer the preset is to your disc, the more accurate the picture. With a project open, "Project settings" lets you change the preset or edit the values, and "Save parameters as preset" keeps your own. Built-in presets cannot be deleted.

Blu-ray is limited to 25 GB single-layer discs.

---

## 5. 设计 / Design

### 5.1 图层与画布 / Layers and canvas

#### 中文

![设计页](images/manual/zh-design.png)

*设计页*

- **导入图片**：支持 PNG、JPEG、BMP、TIFF、GIF，以及不超过 32 MiB 的 SVG。可以一次导入多张，也可以直接拖进设计页。SVG 里的滤镜、遮罩和复杂样式可能被简化或忽略。
- **图层**：每张图片是一个图层。可以“显示 / 隐藏”或“删除图层”。
- **属性**：在画布上点一个图层后，可以修改“图层名”、位置、“旋转 (°)”和“缩放 (%)”。
- **画布操作**：滚轮缩放视图（不改变图片大小）；放大后按住中键拖动来平移；双击空白处恢复到适合窗口。
- **键盘**：方向键每按一次把选中的图层移动 1 mm；Delete 删除选中的图层；Esc 取消选中；旋转时按住 Shift 会吸附到直角。

#### English

![Design page](images/manual/en-design.png)

*Design page*

- **Import images**: PNG, JPEG, BMP, TIFF, GIF, and SVG up to 32 MiB. Import several at once, or drag them onto the Design page. Filters, masks and complex styles in an SVG may be simplified or ignored.
- **Layers**: each picture is a layer. Use "Show / Hide" or "Delete layer".
- **Properties**: after clicking a layer on the canvas you can edit its "Layer name", position, "Rotation (°)" and "Scale (%)".
- **Canvas**: scroll to zoom the view (the artwork keeps its size); middle-drag to pan when zoomed in; double-click empty space to fit the window again.
- **Keyboard**: the arrow keys move the selected layer 1 mm per press; Delete removes it; Esc deselects it; holding Shift while rotating snaps to right angles.

### 5.2 影调 / Tone

| 中文 | English | 说明 / Meaning |
| --- | --- | --- |
| 抖动强度 | Dithering | 0–100%。数值越高，中间调越靠黑白点的疏密来表现。 / 0–100%. Higher values render mid-tones through the density of dark and light points. |
| 亮度 | Brightness | 整体调亮或调暗。 / Makes the whole picture lighter or darker. |
| 灰阶档位 | Gray levels | 仅 CD：“2 级”或“4 级”。4 级用四种色调，细节更好。 / CD only: "2 levels" or "4 levels". Four levels use four tones and show finer detail. |
| sRGB 线性化 | sRGB linearization | 可能使盘面上的图案更明显。 / May improve the visibility of the artwork. |
| 反转 3T / 6T 映射 | Invert 3T / 6T mapping | 蓝光：交换暗部与亮部。 / Blu-ray: swaps dark and light regions. |
| 恢复默认 | Reset defaults | 恢复默认影调。 / Restores the default tone settings. |

### 5.3 随盘文件 / Disc files

#### 中文

想在盘里同时放普通文件，可以在“随盘文件”里选一个“文件夹”（留空则整盘只绘图），并选“文件位置”：“内圈”或“外圈”。

- CD 工程：不附文件时生成音轨；附了文件会自动改为数据盘。
- “避开最外缘”：文件放在外圈时，把数据区末尾内移到标准容量的约 95%，避开刻录质量较差的最外缘。
- 画布和预览用蓝色标出文件区（含文件系统）。
- 文件太多时会提示“数据超出光盘容量”。

#### English

To put ordinary files on the same disc, choose a "Folder" under "Disc files" (leave it empty for a picture-only disc) and a "File placement": "Inner ring" or "Outer ring".

- CD projects: without files an audio track is generated; with files the disc switches to a data disc automatically.
- "Avoid the outer edge": when files are in the outer ring, moves the end of the data area inward to about 95% of the standard capacity, away from the poorer-quality outermost edge.
- The canvas and the previews mark the file area (including the file system) in blue.
- With too many files you see "Data exceeds the disc capacity".

### 5.4 音乐（CD-Extra）与 CD-TEXT / Music (CD-Extra) and CD-TEXT

#### 中文

这两张卡片只在 CD 工程中有用。

**音乐（CD-Extra）**

- 选“整盘图片”时整张盘只放图片；选“音乐 + 图片”后，音乐写在内圈的第 1 区段，图片写在外圈的第 2 区段。
- 点“添加音乐…”加入 WAV、MP3、FLAC、M4A、AAC 或 WMA 文件。用“上移音乐”“下移音乐”“移除音乐”调整。最多 98 首。
- **在设计页，程序只读取每首音乐的长度**，用来计算布局：音轨数就是文件数，不会生成 WAV 文件。只有在刻录或导出时，才把音乐转换成 CD 音频。44.1 kHz、16 位、立体声的 WAV 会原样写入，不转换。
- 卡片显示音乐区、区段间隔和图片区各自的半径范围与“盘面占比”。音乐越长，图片区越靠外、越小。画布上标出音乐区和区段间隔，这两部分不会出现图案，请把画面主体放在图片区内。
- 从设计页直接刻录时，曲目之间是 2 秒间隔，不足 4 秒的曲目会补静音。想自己设定每首前的停顿，请用 CD Extra 窗口（第 8.2 节）。
- 无法使用的文件会标红（如“文件不存在”“无法读取”），需要删除或替换。音乐太长、放不下图片区段时也会提示。

**CD-TEXT**

- 勾选“写入 CD-TEXT”后，填写“专辑名”“专辑艺术家”，以及“各曲曲名与艺术家”。“从标签读取”会用音乐文件自带的标签填写。
- 没有音乐的纯图片音频 CD 也可以写 CD-TEXT：填“图片音轨（曲名 / 艺术家）”。
- 带随盘文件的数据 CD 不能写 CD-TEXT。
- 文字太长时程序会提示缩短标题。
- 文字请尽量用英文或拼音，原因见第 8.2.3 节。

#### English

These two cards matter only in CD projects.

**Music (CD-Extra)**

- "Picture only" fills the whole disc with the picture; with "Music + picture" the music goes into session 1 on the inner rings and the picture into session 2 on the outer rings.
- Click "Add music…" to add WAV, MP3, FLAC, M4A, AAC or WMA files. Arrange them with "Move track up", "Move track down" and "Remove track". Up to 98 tracks.
- **On the Design page the app only reads the length of each file** to work out the layout: the number of tracks is the number of files, and no WAV file is written. The music is converted to CD audio only when you burn or export. A 44.1 kHz 16-bit stereo WAV is written as it is, without conversion.
- The card shows the radius range and the "Disc area" share of the music, the session gap and the picture. The longer the music, the further out and the smaller the picture. The canvas marks the music area and the session gap; nothing is drawn there, so keep the subject inside the picture area.
- When you burn straight from the Design-page music, tracks are separated by 2-second gaps and tracks shorter than 4 seconds are padded with silence. To set the gap before each track yourself, use the CD Extra window (section 8.2).
- Files that cannot be used are marked in red (for example "File not found" or "Cannot be read") and must be removed or replaced. You are also told when the music is too long to leave room for the picture session.

**CD-TEXT**

- Tick "Write CD-TEXT", then fill in "Album title", "Album artist" and the "Track titles and artists". "Read from tags" fills them from the tags of the music files.
- A picture-only audio CD without music can carry CD-TEXT too: fill in "Picture track (title / artist)".
- A data CD with disc files cannot carry CD-TEXT.
- If the text is too long, the app asks you to shorten the titles.
- Keep the text in Latin letters where you can; section 8.2.3 explains why.

---

## 6. 预览 / Preview

### 中文

![预览页](images/manual/zh-preview.png)

*预览页*

预览页在电脑上模拟盘面效果，不会碰盘片。

| 模式 | 作用 |
| --- | --- |
| 设计投影 | 按工程参数把设计图投到盘面上，速度快，适合边改边看。 |
| 成品读回 | 读取已经生成的镜像或音轨文件，还原它在盘面上的样子。 |

- “实测参数与预览精度（高级）”里可以填实测的“内半径 (mm)”“外半径 (mm)”，并调整“导出尺寸 (px)”（64–8192）和“每扇区采样”。尺寸越大越细，刷新越慢。
- CD 的“逆交织”：如果音轨生成时启用了延迟交织，这里要勾选。
- “刷新预览”重新计算；“导出预览”把当前预览图保存到输入来源所在的文件夹。
- 蓝色表示文件区。CD Extra 工程还会标出音乐区段和区段间隔。

预览只是模拟，实际效果要以刻出来的盘为准。

### English

![Preview page](images/manual/en-preview.png)

*Preview page*

The Preview page simulates the disc surface on the computer and never touches a disc.

| Mode | What it does |
| --- | --- |
| Design projection | Maps the design onto the disc using the project parameters. Fast; good for checking while you edit. |
| Output readback | Reads an image or track file that has already been generated and reconstructs how it looks on the disc. |

- Under "Advanced preview settings" you can enter the measured "Inner r (mm)" and "Outer r (mm)" and adjust "Output size (px)" (64–8192) and "Samples/sector". Larger sizes show more detail but refresh more slowly.
- "Deinterleave" (CD): tick it if the audio track was generated with delay interleaving.
- "Refresh preview" recalculates; "Export preview" saves the current preview picture to the folder of the input source.
- Blue marks the file area. A CD Extra project also marks the music session and the session gap.

The preview is only a simulation; the burned disc is what counts.

---

## 7. 导出 / Export

### 中文

![导出页](images/manual/zh-export.png)

*导出页*

导出页把设计页的合成图生成为可刻录的文件，供其他刻录软件使用。几何参数（半径、扇区、轨距）在“工程设置”里修改。

| 工程类型 | 输出 |
| --- | --- |
| CD，不带随盘文件 | 音轨：WAV（推荐）或 RAW。勾选“同时导出 CUE 文件”会一并生成 CUE。 |
| CD，带随盘文件 | CD 数据盘 ISO。 |
| CD，音乐 + 图片（CD-Extra） | 只导出第 2 区段（图片数据轨）的 ISO。 |
| DVD、蓝光 | ISO 镜像。 |

- **启用 CD-DA 延迟交织**：不清楚的话保持勾选。
- **卷标**：最多 16 个字符。
- **DVD 兼容性（实验性）**：可尝试改善部分光驱与盘片组合的刻录稳定性，有三档（1 · 轻度、2 · 强力、3 · 分区）；盘面纹理和对比度可能变化。
- **实测第 2 区段起点 LBA（可选）**：仅 CD-Extra。留空时按预计起点生成。用其他软件刻录时，要先刻音乐区段并保持可追加，读出第 2 区段的实际起点（`cdrecord -msinfo` 输出的第二个数），填在这里后重新生成。起点不对，图片会转动，文件也读不出。
- 生成的文件旁边会有一个同名的 `.json` 文件，记录几何和影调。移动镜像或音轨时请一起移动它。
- 用外部软件刻 CD 音轨：ImgBurn 打开 `.cue` 文件；cdrecord 用 `-audio`，不要加 `-swab`。

生成完成后，可以点“查看读回预览”在预览页检查，或点“打开输出位置”。

### English

![Export page](images/manual/en-export.png)

*Export page*

The Export page turns the design composite into a burnable file for other burning software. Geometry (radii, sectors, track pitch) is edited in "Project settings".

| Project type | Output |
| --- | --- |
| CD without disc files | An audio track: WAV (recommended) or RAW. "Also export a CUE file" writes a CUE with it. |
| CD with disc files | A CD data disc ISO. |
| CD with music + picture (CD-Extra) | Only the ISO of session 2 (the picture data track). |
| DVD, Blu-ray | An ISO image. |

- **Enable CD-DA delay interleaving**: leave it on if unsure.
- **Volume label**: up to 16 characters.
- **DVD compatibility (experimental)**: may improve recording on some drive and media combinations, with three levels (1 · Light, 2 · Strong, 3 · Zone); texture and contrast may change.
- **Measured session 2 start LBA (optional)**: CD-Extra only. Leave it empty to use the predicted start. When burning with other software, write the music session first and keep the disc appendable, read the real start of session 2 (the second number printed by `cdrecord -msinfo`), enter it here and generate again. With a wrong start the picture is rotated and the files cannot be read.
- A `.json` file with the same name is written next to the output and records the geometry and tone. Move it together with the image or track.
- Burning a CD track with other software: open the `.cue` file in ImgBurn; with cdrecord use `-audio` and do not add `-swab`.

When generation finishes you can click "Preview output" to check it on the Preview page, or "Open output folder".

---

## 8. 刻录 / Burn

### 8.1 刻录页 / The Burn page

#### 中文

![刻录页（已放入空白 CD-R）](images/manual/zh-burn.png)

*刻录页（已放入空白 CD-R）*

刻录页把数据直接写入光盘，不需要先生成镜像文件。

**页面内容**

| 界面元素 | 作用 |
| --- | --- |
| 写入内容 | “设计页合成图”或“标定图案”。 |
| CD Extra 刻录包 | 仅 CD 工程。点“打开刻录包工具…”进入 CD Extra 窗口（第 8.2 节）。 |
| 刻录机 / 刷新 | 选择刻录机；换了设备后点“刷新”。 |
| 刻录速度 / 读取盘片 | 放入盘片后点“读取盘片”读出可选速度。默认“自动（最低速率，推荐）”，以降低写入错误率。 |
| 光驱信息 | 查看光驱型号、固件、介质类型、状态、媒体 ID 等。 |
| 刻录完成后弹出光盘 | 成功刻完后自动弹出。模拟写入和失败的刻录不会弹出。 |
| 允许覆写已写入的 DVD±RW（整盘擦除） | 只对 DVD+RW／DVD-RW 有效；DVD-R 和 DVD+R 仍必须是空白盘。 |
| 我确认已放入要刻录的盘片 | 开始前必须勾选。 |
| 开始流式刻录 / 取消刻录 | 开始或中止。按钮不可用时，按钮上会直接写明原因。 |

**CD-Extra 工程（设计页选了“音乐 + 图片”）另有：**

| 界面元素 | 作用 |
| --- | --- |
| 模拟写入（不改变盘片） | 光驱走完全部写入命令但不改变盘片，用来确认光驱是否接受这种写法。需要放入空白 CD-R。 |
| 刻录后读回校验图案（较慢） | 封盘后把图案逐扇区读回核对。默认不勾选。 |
| 图案断点续写 / 校验… | 图案刻到一半中断后接着刻，或对已封盘的盘做只读校验。 |
| 音轨刻录范围 | 显示每首音乐落在盘面的哪一段。 |

**盘片要求**

- 一次写入的盘片（CD-R、DVD±R、BD-R）必须是空白盘。
- 可擦写盘（CD-RW、DVD±RW、BD-RE）在擦除、格式化或覆写前，程序会另外弹出确认，原有数据会丢失。
- 蓝光支持空白单层 BD-R，以及可验证为无备用区布局的 25 GB 单层 BD-RE。

**过程与结果**

- 进度显示在窗口底部的任务栏；展开“任务详情”可以查看或清空日志。
- 刻录过程中，中断、断电或电脑生成数据的速度跟不上，都可能使盘片报废。刻录时不要取出盘片，也尽量不要让电脑休眠。
- 刻完后提示“刻录完成，可以取出光盘”。

#### English

![Burn page (with a blank CD-R inserted)](images/manual/en-burn.png)

*Burn page (with a blank CD-R inserted)*

The Burn page streams data straight to the disc, without generating an image file first.

**What is on the page**

| Element | What it does |
| --- | --- |
| Content to write | "Design composite" or "Calibration pattern". |
| CD Extra burn packages | CD projects only. "Open the package tool…" opens the CD Extra window (section 8.2). |
| Recorder / Refresh | Select the recorder; click "Refresh" after changing devices. |
| Write speed / Read disc | With a disc inserted, "Read disc" reads the speeds it supports. The default is "Automatic (lowest speed, recommended)", which reduces write errors. |
| Drive information | Shows the drive model, firmware, media type, state, media ID and more. |
| Eject disc after burning | Ejects after a successful burn. Nothing is ejected after a test write or a failed burn. |
| Allow overwriting a used DVD±RW (erases the whole disc) | Applies to DVD+RW/DVD-RW only; DVD-R and DVD+R must still be blank. |
| I have inserted the disc I want to burn | Must be ticked before you start. |
| Start streaming burn / Cancel burn | Starts or stops. When the button is disabled, it says why on the button itself. |

**A CD-Extra project ("Music + picture" on the Design page) also has:**

| Element | What it does |
| --- | --- |
| Test write (the disc is not changed) | The recorder runs every write command without changing the disc, to check that it accepts this way of writing. A blank CD-R must be loaded. |
| Read the picture back and verify it after burning (slower) | After the disc is closed, the picture is read back sector by sector and compared. Off by default. |
| Resume or verify picture… | Continues a picture that stopped halfway, or verifies a closed disc read-only. |
| Track burn ranges | Shows where each music track lands on the disc. |

**Disc rules**

- Write-once discs (CD-R, DVD±R, BD-R) must be blank.
- For rewritable discs (CD-RW, DVD±RW, BD-RE) the app asks again before erasing, formatting or overwriting; existing data is lost.
- Blu-ray: blank single-layer BD-R, and 25 GB single-layer BD-RE with a verifiable layout without spare areas.

**Progress and result**

- Progress is shown in the task bar at the bottom of the window; expand "Task details" to read or clear the log.
- An interruption, a power loss or the computer not generating data fast enough can ruin the disc. Do not remove the disc while burning, and try not to let the computer sleep.
- At the end you see "Burn complete. You can remove the disc."

### 8.2 CD Extra

#### 8.2.1 两种做法 / Two ways to make one

##### 中文

![CD Extra 窗口（图为 WinUI 版；WPF 版内容相同，是独立窗口）](images/manual/zh-cdextra.png)

*CD Extra 窗口（图为 WinUI 版；WPF 版内容相同，是独立窗口）*

CD Extra 盘的内圈是音乐（CD 机只播放这一部分），外圈是图案。请使用空白 CD-R。有两种做法：

| 做法 | 适合 |
| --- | --- |
| 在设计页添加音乐，然后在刻录页点“开始流式刻录” | 步骤最少。曲间固定 2 秒，CD-TEXT 用设计页填写的内容。 |
| 用 **CD Extra 窗口**准备一个刻录包再刻录 | 可以设定每首前的停顿、单独编辑 CD-TEXT、联网查专辑信息、保存刻录包以后再刻。 |

下面说明 CD Extra 窗口。打开方法：打开一个 CD 工程，进入“刻录”页，在“写入内容”下面的“CD Extra 刻录包”卡片中点“打开刻录包工具…”。

窗口使用当前工程的图案与影调。准备新的刻录包前，要先在设计页导入图案；只是打开已有的刻录包则不需要。

这个窗口的语言跟随 Windows 显示语言（见 2.5 节）。

![入口：刻录页“写入内容”下面的“CD Extra 刻录包”卡片，点“打开刻录包工具…”](images/manual/zh-burn.png)

*入口：刻录页“写入内容”下面的“CD Extra 刻录包”卡片，点“打开刻录包工具…”*

**窗口一览**

| 区域 | 位置 | 用来做什么 |
| --- | --- | --- |
| 音乐曲目 | 左侧上半 | 添加音乐、调整顺序、设定每首前的停顿（8.2.2） |
| CD-TEXT | 左侧下半（向下滚动） | 勾选是否写入，填写专辑名、曲名、艺术家，在线查找（8.2.3、8.2.4） |
| 刻录包 | 右上 | 准备新的刻录包或打开已有的；准备好后显示摘要和音轨刻录范围（8.2.5） |
| 刻录机和介质 | 右下 | 选刻录机和倍速，读回校验与弹出选项，检查空白盘，断点续写（8.2.5、8.2.6） |
| 底部一栏 | 窗口底部，始终可见 | 当前状态与进度条、“历史日志…”、“取消任务”、“刻录此包…”，下面是任务日志 |

##### English

![The CD Extra window (WinUI edition shown; the WPF edition has the same content in a separate window)](images/manual/en-cdextra.png)

*The CD Extra window (WinUI edition shown; the WPF edition has the same content in a separate window)*

A CD Extra disc has music on the inner rings (the only part a CD player plays) and the picture on the outer rings. Use a blank CD-R. There are two ways to make one:

| Way | Good for |
| --- | --- |
| Add music on the Design page, then click "Start streaming burn" on the Burn page | The fewest steps. Gaps are fixed at 2 seconds and CD-TEXT is what you entered on the Design page. |
| Prepare a package in the **CD Extra window** and burn that | Setting the gap before each track, editing CD-TEXT separately, looking up album info online, and keeping the package to burn later. |

The rest of this section describes the CD Extra window. To open it: open a CD project, go to the "Burn" page and, in the "CD Extra burn packages" card below "Content to write", click "Open the package tool…".

The window uses the current project's picture and tone. To prepare a new package you must first import a picture on the Design page; opening an existing package does not need one.

This window follows the Windows display language (see section 2.5).

![Where to open it: the "CD Extra burn packages" card below "Content to write" on the Burn page, "Open the package tool…"](images/manual/en-burn.png)

*Where to open it: the "CD Extra burn packages" card below "Content to write" on the Burn page, "Open the package tool…"*

**The window at a glance**

| Area | Where | What it is for |
| --- | --- | --- |
| Music tracks | Upper left | Add music, change the order, set the gap before each track (8.2.2) |
| CD-TEXT | Lower left (scroll down) | Choose whether to write it; album title, track titles, artists; online lookup (8.2.3, 8.2.4) |
| Package | Upper right | Prepare a new package or open an existing one; shows the summary and the burn range of the tracks once ready (8.2.5) |
| Recorder and medium | Lower right | Recorder and speed, the read-back and eject options, the blank-disc check, resuming (8.2.5, 8.2.6) |
| Bottom bar | Bottom of the window, always visible | Status and progress bar, "History logs…", "Cancel task", "Burn this package…", with the task log below |

#### 8.2.2 音乐与曲间停顿 / Music and track gaps

##### 中文

![加入三首音乐后：第 1 首没有“前停顿”，从第 2 首起每首右侧可以填秒数；改动后右上角提示“音乐列表已变化，请重新准备刻录包”](images/manual/zh-cdextra-music.png)

*加入三首音乐后：第 1 首没有“前停顿”，从第 2 首起每首右侧可以填秒数；改动后右上角提示“音乐列表已变化，请重新准备刻录包”*

1. 点“添加音乐…”，选 WAV、MP3、FLAC、M4A、AAC 或 WMA 文件（能否解码取决于 Windows 的解码器）。
2. 列表顺序就是播放顺序。用“按文件名排序”“上移”“下移”“移除”调整。
3. 从第 2 首起，每首右侧的“前停顿”可以填 0–60 秒；0 表示紧接上一首播放（无缝）。“全部不停顿”和“全部 2 秒”可以一次设好。
4. 停顿不是 2 秒时，需要光驱支持 SAO 写入。光驱不支持时，刻录前会先问你，可以选“改用 2 秒继续”。

##### English

![With three tracks added: track 1 has no "Gap before"; from track 2 on the seconds can be typed on the right; after a change the Package card says to prepare the package again](images/manual/en-cdextra-music.png)

*With three tracks added: track 1 has no "Gap before"; from track 2 on the seconds can be typed on the right; after a change the Package card says to prepare the package again*

1. Click "Add music…" and choose WAV, MP3, FLAC, M4A, AAC or WMA files (what can be decoded depends on the Windows decoders).
2. The list order is the play order. Arrange it with "Sort by file name", "Move up", "Move down" and "Remove".
3. From track 2 on, "Gap before" on the right of each track takes 0–60 seconds; 0 plays straight on from the previous track. "No gaps" and "2 s everywhere" set all of them at once.
4. A gap other than 2 seconds needs a drive that supports SAO writing. If the drive cannot, you are asked before the burn and can choose "Continue with 2 s".

#### 8.2.3 CD-TEXT

##### 中文

![勾选“写入 CD-TEXT”后（向下滚动可见）：信息来源、专辑名、专辑艺术家，以及每首的曲名、艺术家和“来源”列；下方一行显示编码和数据包数量（上限 256）](images/manual/zh-cdextra-cdtext.png)

*勾选“写入 CD-TEXT”后（向下滚动可见）：信息来源、专辑名、专辑艺术家，以及每首的曲名、艺术家和“来源”列；下方一行显示编码和数据包数量（上限 256）*

1. 勾选“写入 CD-TEXT（专辑、曲名、艺术家）”。它默认不勾选。
2. 选“信息来源”：
   - “本窗口导入的音源”：取自上面音乐文件的标签，没有标签时用文件名。
   - “‘设计’页的信息”：取设计页 CD-TEXT 中同一文件的文字；设计页没有的曲目仍用文件标签。
   - 已经手动修改过再切换来源时，程序会先询问，因为切换会替换现有文字。
3. 可以直接修改“专辑名”“专辑艺术家”和每首的“曲名”“艺术家”。
4. 这里的文字只用于本窗口的刻录包，不会改动设计页。

**文字请尽量用英文或拼音（拉丁字母）。** 只要有一项含中文或日文，整张盘的 CD-TEXT 都会改用日文编码（MS-JIS），Windows 媒体播放器、VLC 等不少播放器会显示成乱码。程序会把这些字段标出来，并在准备刻录包前列出来让你确认；这种编码无法表示的字符会写成“？”。可以用下面的在线查找换成官方英文或罗马字名称，或者直接修改标出的字段。

写入 CD-TEXT 需要光驱支持 SAO 写入。光驱不支持时，刻录前会先问你；选“不带 CD-TEXT 继续”后，音乐和图案照常写入，只是盘上没有文字。这时盘片还没有被写入任何数据，也可以取消。

“来源”一列说明每行文字是从哪里来的：“标签”（音乐文件的标签）、“文件名”、“设计页”，或你手动改过。曲目表下面的一行会写出当前编码（纯拉丁字母时是 ISO-8859-1）、占用的数据包数量和 256 的上限；文字太长超出上限时无法准备刻录包，需要缩短。

##### English

![With "Write CD-TEXT" ticked (scroll down to see it): the source, the album title and artist, and each track's title, artist and origin; the line below shows the encoding and the number of packs (256 at most)](images/manual/en-cdextra-cdtext.png)

*With "Write CD-TEXT" ticked (scroll down to see it): the source, the album title and artist, and each track's title, artist and origin; the line below shows the encoding and the number of packs (256 at most)*

1. Tick "Write CD-TEXT (album, titles, artists)". It is off by default.
2. Choose the "Source of the text":
   - "Music added in this window": the tags of the music files above, or the file name when there are none.
   - "The design page's information": the text the Design page's CD-TEXT has for the same file; tracks the Design page lacks keep their file tags.
   - If you have edited the text and then switch the source, the app asks first, because switching replaces the existing text.
3. You can edit "Album title", "Album artist" and each track's "Title" and "Artist" directly.
4. This text is used only for this window's package and does not change the Design page.

**Keep the text in Latin letters where you can.** A single Chinese or Japanese field switches the whole disc's CD-TEXT to a Japanese encoding (MS-JIS), which Windows Media Player, VLC and many other players show as garbage. The app marks those fields and lists them for you to confirm before the package is prepared; characters this encoding cannot store are written as "？". Use the online lookup below to get the official English or romanized names, or edit the marked fields.

Writing CD-TEXT needs a drive that supports SAO writing. If the drive cannot, you are asked before the burn; with "Continue without CD-TEXT" the music and the picture are written as usual, only without text. Nothing has been written to the disc at that point, so you can also cancel.

The origin column tells where each row's text came from: the file's tags, the file name, the Design page, or your own edit. The line under the table states the encoding in use (ISO-8859-1 for plain Latin text), the number of packs used and the limit of 256; text that exceeds the limit cannot be prepared and has to be shortened.

#### 8.2.4 在线查找专辑信息 / Online album lookup

##### 中文

![在线查找卡片：上面填专辑名和艺术家并选来源，左边是搜索结果，右边逐项对照；底部说明查到的内容只填入 CD Extra 窗口](images/manual/zh-cdextra-lookup.png)

*在线查找卡片：上面填专辑名和艺术家并选来源，左边是搜索结果，右边逐项对照；底部说明查到的内容只填入 CD Extra 窗口*

1. 先添加音乐，再点“在线查找专辑信息…”。
2. 选来源：“MusicBrainz（推荐）”或“Apple Music（备选）”。选 Apple Music 时还要选“Apple 区域”（香港、日本或美国）。
3. 填“搜索专辑名”或“搜索艺术家”，点“搜索…”。
4. 每次搜索前都会弹出确认卡片，列出将要发送的文字（只有你填的专辑名和艺术家）。不会发送文件、路径或其他信息。取消则不联网。
5. 在“搜索结果”里点选一个结果，右侧“逐项对照”列出“当前”的文字和“查到的”文字。专辑曲目数和窗口里不一样时，按顺序对应前面的若干首，请自己核对。
6. 勾选想采用的项目。需要时勾选“同时替换每首的艺术家”。
7. 点“填入勾选项”。只有勾选的项目会被填入，而且只改 CD Extra 窗口，不改设计页。

说明：MusicBrainz 上，日文专辑常有罗马字或英文曲目表，华语艺术家常有英文名，但中文曲名通常只有原文。Apple Music 返回所选区域商店的原文，不翻译曲名。查不到时可以改写关键词，或换一个来源或区域。

##### English

![The lookup card: album title, artist and source at the top, search results on the left, the item-by-item comparison on the right; the bottom line says what is found is filled into the CD Extra window only](images/manual/en-cdextra-lookup.png)

*The lookup card: album title, artist and source at the top, search results on the left, the item-by-item comparison on the right; the bottom line says what is found is filled into the CD Extra window only*

1. Add music first, then click "Look up album info online…".
2. Choose the source: "MusicBrainz (recommended)" or "Apple Music (alternative)". For Apple Music also choose the "Apple region" (Hong Kong, Japan or US).
3. Fill in "Album title to search for" or "Artist to search for" and click "Search…".
4. Before every search a confirmation card lists the text that will be sent (only the album title and artist you typed). No files, paths or other information are sent. If you cancel, nothing goes online.
5. Select a result under "Search results"; "Item-by-item comparison" on the right shows the "Current" text next to what was "Found". If the album has a different number of tracks than the window, the first ones are matched in order; check them yourself.
6. Tick the items you want. Tick "Also replace each track's artist" if needed.
7. Click "Fill in the ticked items". Only ticked items are filled in, and only in the CD Extra window, never on the Design page.

Notes: on MusicBrainz, Japanese albums often have a romanized or English track list and Chinese artists often have an English name, but Chinese titles are usually listed in the original only. Apple Music returns the text of the chosen regional store and does not translate titles. If nothing is found, try other keywords, another source or another region.

#### 8.2.5 准备与刻录 / Preparing and burning

##### 中文

![刻录包准备好之后：右上角显示曲目数、音乐时长、CD-TEXT 专辑名、估计的绘图起始半径和刻录包路径；圆盘图是“音轨刻录范围”，内圈的环是音乐，外面是图案；底部日志列出每一步](images/manual/zh-cdextra-package.png)

*刻录包准备好之后：右上角显示曲目数、音乐时长、CD-TEXT 专辑名、估计的绘图起始半径和刻录包路径；圆盘图是“音轨刻录范围”，内圈的环是音乐，外面是图案；底部日志列出每一步*

1. **准备刻录包。** 点“准备刻录包…”，选一个保存目录（程序会在其中新建子目录）。程序生成当前工程的图案，并把音乐、停顿和 CD-TEXT 一起保存；CD-TEXT 写入 `package.cdextra.json`。完成后窗口显示曲目数、音乐时长和估计的绘图起始半径，“音轨刻录范围”显示每首落在盘面的位置。
   - 准备好之后如果又改了音乐列表、曲间停顿或 CD-TEXT，需要重新准备刻录包。
   - “打开刻录包…”可以打开以前准备的刻录包（选其中的 `package.cdextra.json`）。
2. **选刻录机。** 在“刻录机和介质”里选“刻录机”和“请求倍速”；放入盘片后点“刷新”。没有检测到刻录机时仍然可以准备刻录包。
3. **（可选）检查盘片。** “检查空白盘（不刻录）”确认盘片是空白 CD 且容量足够。
4. **选项。**
   - “刻录后读回校验图案（较慢）”：封盘后把整条图案轨再读一遍，和源数据逐字节比较。不勾选可以省下这段时间，也少磨损光驱。默认不勾选。
   - “刻录完成后弹出光盘”：刻完自动弹出。
5. **刻录。** 点“刻录此包…”，在确认卡片上点“开始刻录”。程序先写入音乐并关闭音乐区段，再写入外圈的图案，最后封盘。
6. **看结果。** “任务进度”和“任务日志”显示进展。结束时会说明：写入完成、已封盘，以及图案是“读回校验通过”还是“未读回校验”；写了 CD-TEXT 时还会显示 CD-TEXT 读回是否一致（这项检查很快，不受上面的校验选项影响）。

开始后取消或断电可能使盘片报废。如果音乐区段已经关闭，音乐仍然可以在 CD 机上播放。任务没结束时不能关闭窗口：先点“取消任务”，等设备操作返回。

“历史日志…”可以打开以前任务的日志。

![“刻录机和介质”卡片（图中没有接刻录机，所以按钮是灰的）：刻录机、请求倍速、两个选项、“图案断点续写 / 校验…”和“检查空白盘（不刻录）”](images/manual/zh-cdextra-package-text.png)

*“刻录机和介质”卡片（图中没有接刻录机，所以按钮是灰的）：刻录机、请求倍速、两个选项、“图案断点续写 / 校验…”和“检查空白盘（不刻录）”*

圆盘图下面的一行说明这张盘将用哪种写入方式：带 CD-TEXT 或停顿不是 2 秒时是 SAO，否则是普通的逐轨写入。点圆盘图上的环会选中列表里对应的曲目，反过来也一样。

##### English

![After the package is prepared: the Package card shows the number of tracks, the length of the music, the CD-TEXT album title, the estimated radius where the picture starts and the package path; the disc drawing is the burn range of the tracks, with the music as the inner ring and the picture outside it; the log at the bottom lists every step](images/manual/en-cdextra-package.png)

*After the package is prepared: the Package card shows the number of tracks, the length of the music, the CD-TEXT album title, the estimated radius where the picture starts and the package path; the disc drawing is the burn range of the tracks, with the music as the inner ring and the picture outside it; the log at the bottom lists every step*

1. **Prepare the package.** Click "Prepare package…" and choose where to save it (a subfolder is created there). The app renders the current project's picture and saves it with the music, the gaps and the CD-TEXT; the CD-TEXT goes into `package.cdextra.json`. Afterwards the window shows the number of tracks, the length of the music and the estimated radius where the picture starts, and "Burn range of the tracks" shows where each track lands on the disc.
   - If you change the music list, the gaps or the CD-TEXT afterwards, prepare the package again.
   - "Open package…" opens a package prepared earlier (select its `package.cdextra.json`).
2. **Choose the recorder.** Under "Recorder and medium" choose the "Recorder" and the "Requested speed"; click "Refresh" after inserting a disc. You can still prepare a package when no recorder is found.
3. **(Optional) check the disc.** "Check the blank disc (no burning)" confirms that the disc is a blank CD with enough room.
4. **Options.**
   - "Read back and verify the picture after burning (slower)": after the disc is closed, the whole picture track is read again and compared with the source byte for byte. Leave it unticked to save that time and the wear on the drive. Off by default.
   - "Eject disc after burning": ejects when the burn is done.
5. **Burn.** Click "Burn this package…" and then "Start burning" on the confirmation card. The app writes the music and closes the music session, then writes the picture on the outer rings, then closes the disc.
6. **Check the result.** "Task progress" and "Task log" show what is happening. At the end you are told that the disc is written and closed and whether the picture was verified by read-back or not read back; if CD-TEXT was written, you also see whether it read back the same (that check is quick and is not affected by the verify option above).

Cancelling or losing power after the start may ruin the disc. Once the music session is closed, the music still plays in CD players. The window cannot be closed while a task is running: click "Cancel task" and wait for the device operation to return.

"History logs…" opens the logs of earlier tasks.

![The "Recorder and medium" card (no recorder was connected for this picture, so the buttons are greyed out): recorder, requested speed, the two options, "Resume / verify the picture…" and "Check the blank disc (no burning)"](images/manual/en-cdextra-package-text.png)

*The "Recorder and medium" card (no recorder was connected for this picture, so the buttons are greyed out): recorder, requested speed, the two options, "Resume / verify the picture…" and "Check the blank disc (no burning)"*

The line under the disc drawing names the write method this disc will use: SAO when there is CD-TEXT or a gap other than 2 seconds, plain track-by-track writing otherwise. Clicking a ring in the drawing selects that track in the list, and the other way round.

#### 8.2.6 断点续写与校验 / Resume and verify

##### 中文

如果图案部分刻到一半中断（超时、光驱断开等），程序会留下一个刻录断点。把**同一张盘**留在或放回刻录机，点“图案断点续写 / 校验…”，选择对应的断点，确认后开始：

- 程序先核对原盘和已经写入的部分，确认一致后只续写缺失的部分，然后读回校验整条图案轨。
- 盘已经封盘时，只做只读校验，不再写入。

刻录断点如果在“设置 → 清理”里删除了，就不能再续写。

##### English

If the picture part stops halfway (a timeout, the drive disconnecting and so on), the app keeps a checkpoint of the interrupted burn. Leave or put **the same disc** in the recorder, click "Resume / verify the picture…", choose the matching checkpoint and confirm:

- The app first checks the disc and the part already written; when they match it writes only the missing part and then reads the whole picture track back to verify it.
- If the disc is already closed, it is only verified; nothing more is written.

Once an interrupted burn has been deleted under "Settings → Clean up", it cannot be resumed.

---

## 9. 标定 / Calibration

### 中文

![标定页](images/manual/zh-calibration.png)

*标定页*

不同品牌、不同批次的盘片，实际的内外半径和轨距都略有差别。参数不准时，图案会转动、弯曲或错位。标定就是先刻一张特殊图案的盘，拍照，在照片上取点，让程序反推出这张盘的真实参数。使用的盘片有内置预设且效果满意时，不需要标定。

标定分三个阶段，可以从粗标定开始，也可以在已有合适参数时直接做后面的阶段：

| 阶段 | 用途 | 在照片上做什么 |
| --- | --- | --- |
| 粗标定 | 内外半径还不确定时 | 沿一条半径点出三条宽带的六个交界。 |
| 边界标定 | 已有初值，需要进一步修正半径 | 沿清楚的明暗交界描点，可以分段描。 |
| 精细标定 | 检查最终几何，并可拟合三次轨距分布 | 沿十字线的一条细臂，由内向外描点。 |

基本流程：

1. 在侧边栏打开“标定”，选阶段、盘型和预设，核对半径和扇区数，新建标靶。
2. 在本页生成镜像或音轨，或前往流式刻录，把标定图案刻到一张空白盘上。程序会同时保存一份标定记录（`.calibration.json`）。
3. 给刻好的盘拍照或扫描，要拍清整个实体外缘和中心孔。
4. 打开这张盘对应的标定记录，点“导入盘片照片”，选“盘片尺寸”，把控制点拖到实体外缘和实体内缘（不是刻录区边界，也不是透明塑料环），点“计算矫正”，检查后确认。
5. 按阶段要求在矫正后的照片上取点，点“反推参数”。滚轮缩放，右键拖动平移，拖动已有的点可以修正，Delete 删除选中的点。
6. 对照预测曲线和照片，确认贴合后点“应用标定参数”。
7. 要在绘图工程里使用结果：先应用，再“保存为预设”，然后回到工程里选这个预设。

每张标定盘都要用它自己生成时保存的记录和它自己的照片。用“保存标定记录”可以保存照片和取点，下次接着做。

完整说明和带实拍图的教程见仓库的 `docs/CALIBRATION.md` 和 `docs/CALIBRATION_TUTORIAL.md`。

### English

![Calibration page](images/manual/en-calibration.png)

*Calibration page*

Discs of different brands and batches differ slightly in their real inner and outer radii and track pitch. With inaccurate values the picture comes out rotated, bent or misplaced. Calibration means burning a disc with a special pattern, photographing it, marking points on the photo and letting the app work out the real values for that disc. If your disc has a built-in preset and the result looks right, you do not need it.

There are three stages. Start with coarse calibration, or go straight to a later stage when you already have suitable values:

| Stage | When to use | What you do on the photo |
| --- | --- | --- |
| Coarse calibration | The radii are still uncertain | Mark the six edges of the three wide bands along one radius. |
| Boundary calibration | Starting values exist and the radii need refining | Trace clear sections of the light/dark boundary; several sections are fine. |
| Fine calibration | Checking the final geometry, optionally fitting a cubic track pitch | Trace one thin arm of the cross from the inside outwards. |

The basic procedure:

1. Open "Calibration" in the sidebar, choose the stage, disc type and preset, check the radii and sector count, and create a target.
2. Generate the image or track on this page, or open the streaming burn, and burn the calibration pattern to a blank disc. A calibration record (`.calibration.json`) is saved with it.
3. Photograph or scan the burned disc so that the whole physical outer edge and the centre hole are clearly visible.
4. Open the record that belongs to this disc, click "Import disc photo", choose the "Disc size", drag the control points onto the physical outer edge and the physical inner edge (not the edge of the recorded area, not the transparent plastic ring), click "Calculate rectification", check the result and confirm.
5. Mark the points the stage asks for on the rectified photo and click "Solve parameters". Scroll to zoom, right-drag to pan, drag a point to correct it, press Delete to remove the selected point.
6. Compare the predicted curve with the photo; when it fits, click "Apply calibration".
7. To use the result in a drawing project: apply it first, then "Save as preset", then go back to the project and select that preset.

Every calibration disc must be used with the record saved when it was generated and with its own photo. "Save calibration session" keeps the photo and the points so you can continue later.

The full guide and a walkthrough with real photos are in the repository: `docs/CALIBRATION.en.md` and `docs/CALIBRATION_TUTORIAL.en.md`.

---

## 10. 设置 / Settings

### 中文

![设置 · 常规](images/manual/zh-settings-general.png)

*设置 · 常规*

点右上角的设置按钮或按 Ctrl+, 打开。修改后点“保存”才生效；有未保存的修改时关闭，会先问你是否保存。

| 页面 | 内容 |
| --- | --- |
| 通用 | “主题”：跟随系统、深色、浅色。“语言”：见 2.5 节。 |
| 存储 | “默认工程位置”：新建工程对话框的默认位置，留空则使用系统的文档目录。“缓存位置”：设计合成图、预览和缩略图的存放位置；更改后新任务使用新位置，旧缓存不会自动迁移。“清空缓存”删除程序写入缓存目录的缩略图、合成图和预览图片，工程文件和导出文件不受影响。“打开应用数据目录”在资源管理器中打开数据文件夹。 |
| 清理 | 见下。 |
| 关于 | 版本号、“检查更新”、GitHub 链接和许可证文本。 |

**清理页**列出下面几类内容各占多少空间，勾选后点“清理所选”，确认后删除：

| 项目 | 说明 |
| --- | --- |
| 预览缓存 | 缩略图、合成图和预览图片。需要时会重新生成。 |
| 音乐转换缓存 | MP3、FLAC 等音乐转换出的 CD 音频。需要时会重新转换。 |
| CD Extra 日志 | CD Extra 窗口每次任务的历史日志。 |
| 刻录断点 | 刻到一半中断时留下的图案数据。删除后这些盘无法再接着刻。默认不勾选。 |
| CD Extra 刻录包 | 11.1.4 起准备或打开过的刻录包。更早的可以用“查找刻录包…”添加。默认不勾选；删除后无法再用它们刻录。 |

清理只删除程序自己写入的文件。你自己放进刻录包文件夹的文件会保留，正在使用的文件会跳过。“重新计算”刷新占用大小。

**关于“检查更新”：** 这个按钮读取的是原项目（上游）的发布，不会提示本分支的新版本；接受更新会把程序换成上游的版本。本分支的新版本请到本仓库的 Releases 页面查看。

### English

![Settings · General](images/manual/en-settings-general.png)

*Settings · General*

Open it with the settings button at the top right or Ctrl+,. Changes take effect when you click "Save"; closing with unsaved changes asks whether to save them.

| Page | Contents |
| --- | --- |
| General | "Theme": System, Dark, Light. "Language": see section 2.5. |
| Storage | "Default project location": the default folder of the new-project dialog; leave it blank to use the system Documents folder. "Cache location": where composites, previews and thumbnails are kept; after a change new jobs use the new location and existing cache files stay where they are. "Clear cache" deletes the thumbnails, composites and preview images the app wrote to the cache folder; project and export files are kept. "Open app data folder" opens the data folder in Explorer. |
| Clean up | See below. |
| About | The version, "Check for updates", the GitHub link and the licence texts. |

The **Clean up page** lists how much space each of the following takes. Tick items, click "Clean up selected" and confirm to delete them:

| Item | Meaning |
| --- | --- |
| Preview cache | Thumbnails, composites and preview images. They are made again when needed. |
| Music conversion cache | CD audio converted from MP3, FLAC and other music. It is converted again when needed. |
| CD Extra logs | History logs of each task in the CD Extra window. |
| Interrupted burns | Picture data kept when a burn stopped halfway. Without it those discs cannot be resumed. Unticked by default. |
| CD Extra burn packages | Packages prepared or opened since 11.1.4. Add older ones with "Find packages…". Unticked by default; deleted packages can no longer be burned. |

Only files the app wrote are removed. Files you put into a package folder yourself stay, and files in use are skipped. "Recalculate" refreshes the sizes.

**About "Check for updates":** this button reads the releases of the original (upstream) project. It never offers this fork's versions, and accepting an update replaces the app with upstream's. Look for new versions of this fork on its Releases page.

---

## 11. 快捷键 / Keyboard shortcuts

| 按键 / Keys | 中文 | English |
| --- | --- | --- |
| Ctrl+, | 打开设置 | Open settings |
| Ctrl+1 … Ctrl+5 | 切换到设计、导出、刻录、预览、标定 | Switch to Design, Export, Burn, Preview, Calibration |
| Ctrl+S | 保存工程（在标定页：保存标定记录） | Save the project (on the Calibration page: save the calibration session) |
| Ctrl+Shift+S | 工程另存为 | Save the project under another name |
| 方向键 / Arrow keys | 设计页：选中的图层移动 1 mm | Design page: move the selected layer 1 mm |
| Delete | 设计页：删除选中的图层或音乐；标定页：删除选中的点 | Design page: remove the selected layer or track; Calibration page: delete the selected point |
| Esc | 取消选中图层；关闭设置或确认卡片 | Deselect the layer; close Settings or a confirmation card |
| Enter / 空格 Space | 激活获得键盘焦点的侧边栏项 | Activate the sidebar item that has keyboard focus |

---

## 12. 提示与常见问题 / Tips and FAQ

### 中文

**刻录前的建议**

- 程序内刻录是实验性功能。先用便宜的、可以报废的盘试刻。
- 刻录速度保持默认的自动（最低速率）。
- CD-Extra 工程可以先用“模拟写入”确认光驱接受这种写法，再真刻。
- 图案主体不要放在太靠内的位置；CD Extra 盘的音乐区和区段间隔里不会出现图案。

**常见问题**

| 问题 | 回答 |
| --- | --- |
| 图案转动、弯曲或错位 | 盘片参数和工程参数不一致。换用与盘片相符的预设，或做标定（第 9 节）。 |
| 图案很淡或看不清 | 效果取决于盘片、刻录机和固件。可以在“影调”里调整亮度、抖动强度，或试试“sRGB 线性化”；换一种盘片有时差别很大。 |
| 找不到刻录机 | 确认 Windows 能识别这台刻录机，然后点“刷新”。 |
| 读不到刻录速度 | 放入可写的盘片后点“读取盘片”。读不到时程序会自动选择速度。 |
| “开始流式刻录”按钮点不了 | 按钮上会写明原因：有任务在运行、正在准备、没选刻录机，或没勾选确认。 |
| 提示只允许空白盘 | CD-R、DVD±R、BD-R 必须是空白盘。可擦写盘要按提示确认擦除或覆写。 |
| CD 机显示的专辑名、曲名是乱码 | CD-TEXT 里有中文或日文。改用英文或拼音后重新刻一张（见 8.2.3 节）。 |
| 提示光驱无法写入 CD-TEXT，或无法按所选停顿写入 | 光驱不支持所需的 SAO 写入。可以选择不带 CD-TEXT 继续，或改用 2 秒停顿继续；也可以取消，这时盘片还是空白的。 |
| 提示音乐太长 | 音乐区之后没有足够空间放图片区段。减少音乐，或改用“整盘图片”。 |
| 音乐标红 | 文件不存在、没有读取权限，或 Windows 无法解码（可能缺少解码器，或文件已损坏）。删除或替换它。 |
| CD Extra 的图案刻到一半断了 | 不要换盘，用“图案断点续写 / 校验…”接着刻（见 8.2.6 节）。 |
| 用别的软件刻出的 CD 图案有重影 | 用 cdrecord 刻 WAV 或 RAW 音轨时不要加 `-swab`；用 ImgBurn 时打开 `.cue` 文件。不要把 RAW 改名当 WAV 用，需要重新生成。 |
| 用别的软件刻 CD Extra，图案转了一个角度 | 第 2 区段的实际起点和生成时用的不一样。按第 7 节填写“实测第 2 区段起点 LBA”后重新生成。 |
| 点了“检查更新”提示有新版本 | 那是上游项目的版本，不是本分支的（见第 10 节）。 |
| 程序会联网吗 | 只有两种情况：你在“关于”页点“检查更新”；你在 CD Extra 窗口点在线查找并在确认卡片上同意。程序不上传文件，不收集使用数据。 |
| 最近工程打不开 | 工程文件被移动或删除了。用“打开工程”重新找到它，或把这一项从列表中移除。 |
| WinUI 版无法启动 | 确认已经安装 Windows App Runtime 2.7（x64）。 |

### English

**Before you burn**

- Burning inside the app is experimental. Try it first on cheap discs you can afford to lose.
- Leave the write speed on the default automatic (lowest speed) setting.
- For a CD-Extra project, run a "Test write" first to see that the recorder accepts this way of writing, then burn for real.
- Do not put the subject of the picture too far in; on a CD Extra disc nothing is drawn in the music area or the session gap.

**Frequently asked questions**

| Question | Answer |
| --- | --- |
| The picture is rotated, bent or misplaced | The disc's real values differ from the project's. Choose the preset that matches the disc, or calibrate (section 9). |
| The picture is faint or hard to see | The result depends on the disc, the recorder and its firmware. Adjust brightness and dithering under "Tone" or try "sRGB linearization"; a different kind of disc sometimes makes a big difference. |
| No recorder is found | Make sure Windows recognises the recorder, then click "Refresh". |
| No write speeds are shown | Insert a writable disc and click "Read disc". If none can be read, the speed is chosen automatically. |
| "Start streaming burn" cannot be clicked | The button says why: a job is running, the burn is being prepared, no recorder is selected, or the confirmation is not ticked. |
| Only blank discs are allowed | CD-R, DVD±R and BD-R must be blank. For rewritable discs, confirm the erase or overwrite when asked. |
| The CD player shows garbage for the album or titles | The CD-TEXT contains Chinese or Japanese. Change it to Latin letters and burn another disc (see section 8.2.3). |
| The drive cannot write CD-TEXT, or cannot write the chosen gaps | The drive does not support the SAO writing this needs. Continue without CD-TEXT, or continue with 2-second gaps; or cancel, in which case the disc is still blank. |
| The music is too long | No room is left for the picture session after the music. Use less music, or switch to "Picture only". |
| A music file is marked in red | The file is missing, cannot be read, or Windows cannot decode it (a decoder may be missing, or the file is damaged). Remove or replace it. |
| A CD Extra picture stopped halfway | Keep the same disc and continue with "Resume / verify the picture…" (see section 8.2.6). |
| A CD burned with other software shows a double image | With cdrecord, burn the WAV or RAW track without `-swab`; with ImgBurn, open the `.cue` file. Do not rename a RAW file to WAV; generate it again. |
| A CD Extra burned with other software has a rotated picture | Session 2 really starts at a different address from the one used for generation. Fill in "Measured session 2 start LBA" as described in section 7 and generate again. |
| "Check for updates" reports a new version | That is the upstream project's version, not this fork's (see section 10). |
| Does the app go online? | Only in two cases: you click "Check for updates" on the About page; or you start an online lookup in the CD Extra window and agree on the confirmation card. The app uploads no files and collects no usage data. |
| A recent project does not open | The project file was moved or deleted. Find it again with "Open project", or remove the entry from the list. |
| The WinUI edition does not start | Make sure Windows App Runtime 2.7 (x64) is installed. |

---

## 13. 数据保存在哪里 / Where data is stored

### 中文

| 内容 | 位置 |
| --- | --- |
| 工程文件（`.discproj`） | 你在新建工程时选的“保存位置”。 |
| 导出的镜像、音轨和同名 `.json` | 你在导出页选的输出位置。 |
| 标定记录（`.calibration.json`） | 与生成的标定文件放在一起。 |
| CD Extra 刻录包 | 你在“准备刻录包…”时选的目录下的子目录。 |
| 设置、最近工程记录、自定义预设 | `%LOCALAPPDATA%\DiscImageStudio` |
| 音乐转换缓存 | `%LOCALAPPDATA%\DiscImageStudio\MusicCache` |
| CD Extra 历史日志 | `%LOCALAPPDATA%\DiscImageStudio\CDExtra\Logs` |
| CD Extra 刻录断点 | `%LOCALAPPDATA%\DiscImageStudio\CDExtra\Recovery` |
| 预览缓存 | “设置 → 存储”里的“缓存位置”；当前实际使用的目录显示在该页的“缓存”卡片中。 |

“设置 → 存储 → 打开应用数据目录”可以直接打开 `%LOCALAPPDATA%\DiscImageStudio`。WPF 版和 WinUI 版共用这个文件夹。释放空间请用“设置 → 清理”；卸载时是否删除这些数据，由你在卸载程序里选择（见 2.4 节）。

### English

| What | Where |
| --- | --- |
| Project files (`.discproj`) | The "Save location" you chose when creating the project. |
| Exported images and tracks, with their `.json` | The output location you chose on the Export page. |
| Calibration records (`.calibration.json`) | Next to the generated calibration file. |
| CD Extra packages | A subfolder of the folder you chose in "Prepare package…". |
| Settings, the recent-projects list, custom presets | `%LOCALAPPDATA%\DiscImageStudio` |
| Music conversion cache | `%LOCALAPPDATA%\DiscImageStudio\MusicCache` |
| CD Extra history logs | `%LOCALAPPDATA%\DiscImageStudio\CDExtra\Logs` |
| CD Extra interrupted-burn checkpoints | `%LOCALAPPDATA%\DiscImageStudio\CDExtra\Recovery` |
| Preview cache | The "Cache location" under "Settings → Storage"; the folder actually in use is shown in the "Cache" card on that page. |

"Settings → Storage → Open app data folder" opens `%LOCALAPPDATA%\DiscImageStudio` directly. The WPF and WinUI editions share this folder. Use "Settings → Clean up" to free space; whether this data is deleted on uninstall is your choice in the uninstaller (see section 2.4).
