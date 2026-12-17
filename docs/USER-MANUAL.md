# Disc Image Studio 用户手册 / User Manual

**适用版本 / Applies to**　WPF 11.2.2 · WinUI 10.1.24

[CD Extra 操作指南 / CD Extra workflow](#82-cd-extra) · [在线查找专辑信息 / Online album lookup](#824-在线查找专辑信息--online-album-lookup)

> 如果「刻录」页仍会打开独立的 CD Extra 窗口，请参阅[旧版手册](https://github.com/NCC-1701-A/DiscImageStudio/blob/c754826ee5dc7a63905b8a155a6c99c1b9e8a76d/docs/USER-MANUAL.md)。请先在「关于」里核对版本。本文介绍的功能可能早于安装包发布。
>
> If Burn opens a separate CD Extra window, see the [previous manual](https://github.com/NCC-1701-A/DiscImageStudio/blob/c754826ee5dc7a63905b8a155a6c99c1b9e8a76d/docs/USER-MANUAL.md). Check your version in About. This guide can cover features before the corresponding installers are released.

本手册每节先中文、后英文。两版的布局略有差别，CD Extra 的操作步骤相同。

Each section starts in Chinese and continues in English. WPF and WinUI use the same CD Extra workflow with slightly different layouts.

---

## 1. 简介 / About

### 中文

Disc Image Studio 是一个 Windows 程序，用来在 CD、DVD 和单层蓝光盘的**数据面**上刻出肉眼可见的图案。它把图片转换成一种特殊的数据，刻录机按普通方式把这些数据写进盘里，写完后盘面上就能看到图案。

本手册对应的是分支 NCC-1701-A/DiscImageStudio。它在原项目的基础上补全了同一张盘的音乐部分：

- **CD Extra** 把音乐写在内圈，图案写入外圈数据轨。只播放音乐，切勿播放图案轨。
- **CD-TEXT**：把专辑名、艺术家和每首曲名写进盘里，支持的 CD 机和播放软件可以显示。
- **联网查专辑**、**曲间停顿**、**断点续写**、**设置里的清理页**，以及可选安装位置的安装程序。

实际能看到的效果取决于盘片、刻录机、固件和写入方式。程序内的刻录功能属于实验性功能，请只用可以报废的测试盘。

### English

Disc Image Studio is a Windows app that draws a picture you can see with the naked eye on the **data side** of CDs, DVDs and single-layer Blu-ray discs. It converts a picture into special data; a recorder writes that data in the ordinary way, and the picture then shows on the disc surface.

This manual covers the fork NCC-1701-A/DiscImageStudio. On top of the original project it completes the music side of the same disc:

- **CD Extra** puts music on the inner rings and artwork on an outer data track. Play only the music. Never play the artwork track.
- **CD-TEXT**: the album title, artist and every track title are written to the disc and shown by players that support it.
- **Online album lookup**, **track gaps**, **resuming an interrupted burn**, a **Clean up page in Settings**, and an installer that lets you choose the install folder.

What you actually see depends on the disc, the recorder, its firmware and the write method. Burning from inside the app is experimental; use only discs you can afford to lose.

---

## 2. 版本、系统要求、安装与卸载 / Editions, requirements, install and uninstall

### 2.1 版本 / Editions

| 版本 / Edition | 界面 / UI | 说明 / Notes |
| --- | --- | --- |
| 11.1.4 | WPF | 稳定版，已在 Windows 11 和真实刻录机上刻盘验证。没有“读回校验可选”等 11.1.5 之后的改动。 / Stable; burn-tested on Windows 11 with a real recorder. Lacks the changes made from 11.1.5 on, such as the optional read-back. |
| 11.2.2 | WPF | 在设计页编辑音乐和 CD-TEXT，刻录页可导入数据包。 / Edit music and CD-TEXT in Design. Import packages in Burn. |
| 10.1.24 | WinUI 3 | 使用原生 WinUI 控件，功能与 WPF 对应。 / The same workflow with native WinUI controls. |

**验证范围**　本次自动化检查覆盖应用界面和模拟设备。新版本实盘写入、实体颜色和播放器兼容性仍需逐台验证。部分截图沿用旧版，请以当前工作流为准。

**Verification scope**　Automated checks cover the UI and simulated recorders. Physical writes, observed colors and player compatibility still need verification on the target hardware. Some screenshots show earlier releases.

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
- CD Extra 和专辑查询沿用应用语言。安装和卸载界面的语言另由安装程序决定。

#### English

- The **main app** has its own language setting: click the settings button at the top right (or press Ctrl+,), choose "System", 简体中文, 繁體中文, English, 日本語, Türkçe, Español or Čeština under "General → Language", then click "Save".
- CD Extra and album lookup follow the app language. Setup and uninstall use their own language selection.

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

![设计页勾选 CD Extra 和彩色刻录后的画布](images/manual/zh-cdextra-design.png)

*示例工程有三首曲目。左侧选择模式，中间查看图案，下方图例显示音乐、区段间隔与图片各占的空间。*

- **导入图片**：支持 PNG、JPEG、BMP、TIFF、GIF，以及不超过 32 MiB 的 SVG。可以一次导入多张，也可以直接拖进设计页。SVG 里的滤镜、遮罩和复杂样式可能被简化或忽略。
- **图层**：每张图片是一个图层。可以“显示 / 隐藏”或“删除图层”。
- **属性**：在画布上点一个图层后，可以修改“图层名”、位置、“旋转 (°)”和“缩放 (%)”。
- **画布操作**：滚轮缩放视图（不改变图片大小）；放大后按住中键拖动来平移；双击空白处恢复到适合窗口。
- **键盘**：方向键每按一次把选中的图层移动 1 mm；Delete 删除选中的图层；Esc 取消选中；旋转时按住 Shift 会吸附到直角。

#### English

![Design canvas with CD Extra and Color Burning enabled](images/manual/en-cdextra-design.png)

*The sample has three tracks. Choose the mode on the left. The legend below the canvas shows how much space the music, session gap and artwork take up.*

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

**CD Extra**

- 在设计页勾选 **CD Extra**，内圈写音乐，外圈写图案。再勾选 **彩色刻录**，当前画布直接显示 RGBK 效果。取消彩色后恢复黑白。关闭 CD Extra 会保留列表。
- 拖入音乐或点「添加音乐…」选择 WAV、MP3、FLAC、M4A、AAC 或 WMA，最多 98 首。可按文件名排序、逐首移动或移除，也可清空列表。
- **占用空间预览只读音频头或时长元数据。** “≈”表示估算值。已知实际长度的曲目会沿用该值。设计页不生成转换用的 WAV。导出或刻录前会按实际音频长度重新计算，压缩音频的估算与实际时长可能略有不同。
- 卡片显示音乐区、区段间隔和图片区各自的半径范围与“盘面占比”。音乐越长，图片区越靠外、越小。画布上标出音乐区和区段间隔，这两部分不会出现图案，请把画面主体放在图片区内。
- 默认曲间停顿约 2 秒。第 2 首起可在曲目右侧输入 0–60 秒，非默认值需要刻录机支持 SAO。短于 4 秒的曲目会补静音。
- 音源被移动后，曲目仍保留在原位。双击缺失的曲名，或选中该行后按 **Enter**，再选择文件。取消选择会保留原路径。文件仍在原处时，双击不会打开文件选择框。

**CD-TEXT**

- 勾选“写入 CD-TEXT”后，填写“专辑名”“专辑艺术家”，以及“各曲曲名与艺术家”。“从标签读取”会用音乐文件自带的标签填写。
- 没有音乐的纯图片音频 CD 也可以写 CD-TEXT：填“图片音轨（曲名 / 艺术家）”。
- 带随盘文件的数据 CD 不能写 CD-TEXT。
- 文字太长时程序会提示缩短标题。
- 文字请尽量用英文或拼音，原因见第 8.2.3 节。

#### English

These two cards matter only in CD projects.

**CD Extra**

- In Design, enable **CD Extra** for music on the inner rings and artwork outside. **Color Burning** switches the same canvas to RGBK. Clear it to restore monochrome. Disabling CD Extra keeps the playlist.
- Drag in up to 98 WAV, MP3, FLAC, M4A, AAC or WMA files or use the file picker. Sort by file name, move or remove individual tracks, or clear the list.
- **Design reads the audio header or duration metadata.** An “≈” marks an estimate. Known decoded lengths take precedence. Design creates no converted WAV. Export and burn check the actual audio length, which can differ slightly for compressed files.
- The card shows the radius range and the "Disc area" share of the music, the session gap and the picture. The longer the music, the further out and the smaller the picture. The canvas marks the music area and the session gap; nothing is drawn there, so keep the subject inside the picture area.
- Gaps default to about 2 seconds. Enter 0–60 seconds from the second row onwards. Custom values require SAO. Tracks shorter than 4 seconds are padded with silence.
- A missing track keeps its place. Double-click its name or select the row and press **Enter** to choose the file. Cancel to keep the old path. The picker opens only for missing files.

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

![彩色 CD Extra 数据包导出](images/manual/zh-cdextra-export.png)

*「导出数据包…」保存整套文件。要再次使用，前往「刻录」页导入。*

普通工程可导出镜像或音轨，交给其他软件刻录。CD Extra 可以直接刻录，也可以导出数据包，方便以后继续使用。要调整半径、扇区或轨距，请打开「工程设置」。

| 工程类型 | 输出 |
| --- | --- |
| CD，不带随盘文件 | 音轨：WAV（推荐）或 RAW。勾选“同时导出 CUE 文件”会一并生成 CUE。 |
| CD，带随盘文件 | CD 数据盘 ISO。 |
| 标准 CD Extra | 导出数据包，或单独生成第 2 区段的 ISO。 |
| 彩色 CD Extra（RAW 96） | 导出包含 artwork.rgbk 的数据包。图案轨不含文件系统。 |
| DVD、蓝光 | ISO 镜像。 |

- **启用 CD-DA 延迟交织**：不清楚的话保持勾选。
- **卷标**：最多 16 个字符。
- **DVD 兼容性（实验性）**：可尝试改善部分光驱与盘片组合的刻录稳定性，有三档（1 · 轻度、2 · 强力、3 · 分区）；盘面纹理和对比度可能变化。
- **实测第 2 区段起点 LBA（可选）** 仅适用于标准 CD Extra 的 ISO 导出。留空时按预计起点生成。用其他软件刻录时，要先刻音乐区段并保持可追加，读出第 2 区段的实际起点（`cdrecord -msinfo` 输出的第二个数），填在这里后重新生成。起点不对，图片会转动，文件也读不出。
- 生成的文件旁边会有一个同名的 `.json` 文件，记录几何和影调。移动镜像或音轨时请一起移动它。
- 用外部软件刻 CD 音轨：ImgBurn 打开 `.cue` 文件；cdrecord 用 `-audio`，不要加 `-swab`。

生成完成后，可以点“查看读回预览”在预览页检查，或点“打开输出位置”。

### English

![Exporting a color CD Extra package](images/manual/en-cdextra-export.png)

*Export package… saves the files together. Import them again from the Burn page.*

For ordinary projects, export an image or audio track for use with other software. For CD Extra, burn directly or export a package for later. Adjust radii, sector counts and track pitch in Project settings.

| Project type | Output |
| --- | --- |
| CD without disc files | An audio track: WAV (recommended) or RAW. "Also export a CUE file" writes a CUE with it. |
| CD with disc files | A CD data disc ISO. |
| Standard CD Extra | Export a package or generate an ISO of session 2. |
| Color CD Extra (RAW 96) | Export a package containing artwork.rgbk. The artwork track has no file system. |
| DVD, Blu-ray | An ISO image. |

- **Enable CD-DA delay interleaving**: leave it on if unsure.
- **Volume label**: up to 16 characters.
- **DVD compatibility (experimental)**: may improve recording on some drive and media combinations, with three levels (1 · Light, 2 · Strong, 3 · Zone); texture and contrast may change.
- **Measured session 2 start LBA (optional)** applies to standard CD Extra ISO export only. Leave it empty to use the predicted start. When burning with other software, write the music session first and keep the disc appendable, read the real start of session 2 (the second number printed by `cdrecord -msinfo`), enter it here and generate again. With a wrong start the picture is rotated and the files cannot be read.
- A `.json` file with the same name is written next to the output and records the geometry and tone. Move it together with the image or track.
- Burning a CD track with other software: open the `.cue` file in ImgBurn; with cdrecord use `-audio` and do not add `-swab`.

When generation finishes you can click "Preview output" to check it on the Preview page, or "Open output folder".

---

## 8. 刻录 / Burn

### 8.1 刻录页 / The Burn page

#### 中文

![刻录页的写入内容和导入数据包按钮](images/manual/zh-cdextra-burn.png)

*在「写入内容」中可导入已有数据包。示例使用彩色 CD Extra，确认页会列出设备、模式和写入范围。*

刻录页把数据直接写入光盘，不需要先生成镜像文件。

**页面内容**

| 界面元素 | 作用 |
| --- | --- |
| 写入内容 | 核对当前图案来源和写入模式。CD 工程还可点「导入数据包…」，选择包内的 `package.cdextra.json`。 |
| CD 工程的模式 | 只读。要在普通、标准 CD Extra 和彩色 CD Extra 间切换，请返回设计页。 |
| 刻录机 / 刷新 | 选择刻录机；换了设备后点“刷新”。 |
| 刻录速度 / 读取盘片 | 放入盘片后点“读取盘片”读出可选速度。默认“自动（最低速率，推荐）”，以降低写入错误率。 |
| 光驱信息 | 查看光驱型号、固件、介质类型、状态、媒体 ID 等。 |
| 刻录完成后弹出光盘 | 成功刻完后自动弹出。模拟写入和失败的刻录不会弹出。 |
| 允许覆写已写入的 DVD±RW（整盘擦除） | 只对 DVD+RW／DVD-RW 有效；DVD-R 和 DVD+R 仍必须是空白盘。 |
| 我确认已放入要刻录的盘片 | 开始前必须勾选。 |
| 开始流式刻录 / 取消刻录 | 开始或中止。按钮不可用时，按钮上会直接写明原因。 |

**在设计页勾选 CD Extra 后，刻录页会显示以下操作。**

| 界面元素 | 作用 |
| --- | --- |
| 模拟写入（不改变盘片） | 仅标准模式可用，需要支持此功能的刻录机。彩色模式不能模拟。 |
| 刻录后读回校验图案 | 勾选后校验完整图案轨。未勾选时标准模式不读回，彩色模式仍抽检 180 个扇区。 |
| 图案断点续写 / 校验… | 仅标准模式。使用原盘和断点续写，已封盘时只读校验。 |
| 检查空白盘、历史日志 | 核对空白盘容量或查看已保存的任务记录。曲目分区图在设计页。 |

**盘片要求**

- 一次写入的盘片（CD-R、DVD±R、BD-R）必须是空白盘。
- 可擦写盘（CD-RW、DVD±RW、BD-RE）在擦除、格式化或覆写前，程序会另外弹出确认，原有数据会丢失。
- 蓝光支持空白单层 BD-R，以及可验证为无备用区布局的 25 GB 单层 BD-RE。

**过程与结果**

- 进度显示在窗口底部的任务栏；展开“任务详情”可以查看或清空日志。
- 刻录过程中，中断、断电或电脑生成数据的速度跟不上，都可能使盘片报废。刻录时不要取出盘片，也尽量不要让电脑休眠。
- 刻完后提示“刻录完成，可以取出光盘”。

#### English

![Content to write and Import package on the Burn page](images/manual/en-cdextra-burn.png)

*Use Import package… under Content to write to reuse an existing package. The example shows color CD Extra. Check the drive, mode and range before confirming.*

The Burn page streams data straight to the disc, without generating an image file first.

**What is on the page**

| Element | What it does |
| --- | --- |
| Content to write | Check the source and mode. For a CD project, choose “Import package…” and select `package.cdextra.json` inside the package folder. |
| CD project mode | Read-only. Select ordinary, standard CD Extra or color CD Extra in Design. |
| Recorder / Refresh | Select the recorder; click "Refresh" after changing devices. |
| Write speed / Read disc | With a disc inserted, "Read disc" reads the speeds it supports. The default is "Automatic (lowest speed, recommended)", which reduces write errors. |
| Drive information | Shows the drive model, firmware, media type, state, media ID and more. |
| Eject disc after burning | Ejects after a successful burn. Nothing is ejected after a test write or a failed burn. |
| Allow overwriting a used DVD±RW (erases the whole disc) | Applies to DVD+RW/DVD-RW only; DVD-R and DVD+R must still be blank. |
| I have inserted the disc I want to burn | Must be ticked before you start. |
| Start streaming burn / Cancel burn | Starts or stops. When the button is disabled, it says why on the button itself. |

**Enabling CD Extra in Design makes the following controls available in Burn.**

| Element | What it does |
| --- | --- |
| Test write | Standard mode only, on a supported recorder. Color mode has no simulation. |
| Verify artwork after burning | Select for a full readback. Otherwise standard mode skips readback and color mode samples 180 sectors. |
| Resume or verify picture… | Standard mode only. Use the original disc and checkpoint. A closed disc is verified read-only. |
| Check blank disc, history | Check available capacity or open a saved log. The track diagram is in Design. |

**Disc rules**

- Write-once discs (CD-R, DVD±R, BD-R) must be blank.
- For rewritable discs (CD-RW, DVD±RW, BD-RE) the app asks again before erasing, formatting or overwriting; existing data is lost.
- Blu-ray: blank single-layer BD-R, and 25 GB single-layer BD-RE with a verifiable layout without spare areas.

**Progress and result**

- Progress is shown in the task bar at the bottom of the window; expand "Task details" to read or clear the log.
- An interruption, a power loss or the computer not generating data fast enough can ruin the disc. Do not remove the disc while burning, and try not to let the computer sleep.
- At the end you see "Burn complete. You can remove the disc."

### 8.2 CD Extra

| 目标 / Task | 从哪里开始 / Where to start |
| --- | --- |
| 新建音乐图案盘 / New music disc with artwork | 设计 → CD Extra / Design → CD Extra |
| 黑白图案和随盘文件 / Monochrome artwork and files | 保持「彩色刻录」关闭 / Leave Color Burning off |
| 彩色图案 / Color artwork | 设计 → CD Extra → 彩色刻录 / Design → CD Extra → Color Burning |
| 复用数据包 / Reuse a package | 刻录 → 写入内容 → 导入数据包… / Burn → Content to write → Import package… |
| 留待以后刻录 / Save for a later burn | 导出 → 导出数据包… / Export → Export package… |

#### 8.2.1 从设计到刻录或导出 / From Design to Burn or Export

1. 在「设计」页导入图案，勾选 **CD Extra**。没加音乐时也能预览图案。添加曲目后，画布会为音乐和区段间隔留出空间。CD Extra 实际刻录或导出数据包前，至少要有一首曲目。
2. 标准模式的黑白图案可与随盘文件共用第二区段。勾选 **彩色刻录** 后，画布自动按 RGBK 校准、影调和可用半径生成预览。图片位置、缩放和旋转仍由原画布控制。实物观感受盘片、光源和观察角度影响。
3. 要直接写盘，进入「刻录」页核对模式、曲目和空间。要保留一套可重用的文件，去「导出」页点「导出数据包…」。直接写盘无需预先导出。

已有数据包时，在「刻录」页点「导入数据包…」，选择 `package.cdextra.json`。在设计页核对导入的图案和曲目。旧包未记录彩色模式时，程序按标准模式载入。需要彩色刻录时，请先核对 RGBK 校准参数。

1. Import artwork in Design and enable **CD Extra**. You can preview the picture before adding music. Adding tracks reserves space for audio and the session gap. Add at least one track before burning a CD Extra disc or exporting its package.
2. Standard artwork can share session 2 with files. **Color Burning** updates the same canvas using the RGBK calibration, tone and available radii. Editing controls stay in place. The physical appearance depends on the medium, lighting and viewing angle.
3. For a direct burn, open Burn and check the mode, tracks and space. To reuse the project later, choose Export → Export package…. You can burn without exporting first.

To use an existing package, choose **Import package…** on the Burn page and select `package.cdextra.json`. Review the artwork and tracks in Design. Older packages that lack a color mode open in standard mode. Check your RGBK calibration before enabling color.

#### 8.2.2 音乐与曲间停顿 / Music and track gaps

曲目表和盘面占比图可以互相选中。检查音乐区、区段间隔和可绘图范围。第 1 首前不设停顿。其余曲目可逐项修改，或点「全部不停顿」「全部 2 秒」。容量包含补静音、停顿及区段开销。第二区段的实际起点由光驱在第一区段结束后报告。

Select a song in the list or its ring in the disc diagram. Review the music area, session gap and remaining artwork area. The first track has no editable gap. Set later gaps individually or apply zero or two seconds to all. Capacity includes padding, gaps and session overhead. The recorder reports the actual start of session 2 after session 1 closes.

#### 8.2.3 CD-TEXT

「写入 CD-TEXT」默认关闭。重开工程或导入数据包后会恢复已保存的文字。启用后可直接编辑专辑名、曲名和艺术家，或点「从标签读取」「在线查找专辑信息…」。从标签读取会重新填充文字，请先保存需要保留的手动修改。检查编码、字符和数据包数量的警告。设备对日文 MS-JIS 和拉丁字符的支持各不相同，无法编码时请修改文字。写入 CD-TEXT 需要支持 SAO 的刻录机。若标准模式询问是否放弃 CD-TEXT，只有明确同意后才会继续。

“Write CD-TEXT” defaults to off. Reopening a project or importing a package restores saved text. Enable CD-TEXT to edit the album, titles and artists, read file tags or look up album details online. Save any manual edits you want to keep before refilling the fields from tags. Review encoding, character and pack-count warnings. Support for Japanese MS-JIS and Latin characters varies by player. Correct unencodable text before continuing. Writing CD-TEXT requires SAO. If standard mode offers to proceed without CD-TEXT, the change requires your confirmation.

#### 8.2.4 在线查找专辑信息 / Online album lookup

##### 中文

![美区 Apple Music 查询窗口和逐项对照区](images/manual/zh-cdextra-us-apple.png)

1. 在「设计」页添加音乐，打开「写入 CD-TEXT」，点「在线查找专辑信息…」。联网查找只使用 **Apple Music（美国区）**。从文件标签读取和手动编辑仍可离线使用。
2. 填写专辑名、艺术家或两者，点「搜索…」。每次搜索前都会显示即将发送的文字。取消后，这次搜索不会发出请求。
3. 确认后，程序将搜索词发送到 `itunes.apple.com`。点选结果时，程序用所选专辑的编号向同一站点获取曲目。音乐、图片、工程文件和本地路径都不会上传。
4. 逐项核对专辑名、艺术家、曲序和曲名。两边曲目数不一致时，只按顺序匹配相同数量的前几首。若版本或曲序不同，先换一个搜索结果，或取消勾选不匹配的项目。
5. 勾选需要填入的字段，核对是否同时替换每首的艺术家，再点「填入勾选项」。改动只保存在工程中，原音频的标签不变。

美区曲库可能没有某个发行版本，返回的文字也不会自动翻译。查不到时可以简化关键词、换一个版本，或从标签读取后手动补全。遇到网络错误或请求过多的提示，请稍后再试。

##### English

![US Apple Music search and comparison panel](images/manual/en-cdextra-us-apple.png)

1. Add tracks in Design, enable **Write CD-TEXT** and choose **Look up album info online**. Online searches use **Apple Music (US)** only. You can still edit the fields or read local tags offline.
2. Enter the album title, artist or both and select **Search…**. Review the text shown before each search. Cancelling sends no request for that search.
3. After confirmation, the app sends the search terms to `itunes.apple.com`. Selecting a result sends its album ID to the same service to fetch the track list. No audio, artwork, project files or local paths are uploaded.
4. Compare the album, artist, track order and titles. If the counts differ, only the first tracks up to the shorter list are paired, in order. Choose another edition or clear the checkboxes for incorrect matches.
5. Choose the fields to use, check whether to replace individual track artists, and apply the checked items. Only the project changes. The source files keep their tags.

The US catalog may lack a particular edition. Names are shown as supplied, without translation. Try fewer keywords, select another edition or read the local tags and fill in any gaps in Design. If the service is unavailable or asks you to slow down, try again later.

#### 8.2.5 数据包与写入 / Packages and writing

- 请保留整个数据包目录。清单、合成图、按顺序排列的 WAV 文件以及标准包附件或彩色母版共同构成数据包。彩色母版可能接近 850 MB。移动文件时请一起移动，避免直接替换包内文件。
- 选择刻录机和盘片支持的速度，检查空白盘，确认写入。若确认框中的模式、曲序或容量不符，请取消并返回设计页。标准模式可选择模拟。若切换模式时仍保留模拟选项，请先核对，程序不会自动改成实刻。
- **彩色 CD Extra 使用空白 CD-R 和支持 RAW 96 的刻录机。请关闭自动播放。禁止把图案数据轨作为音乐播放或提取，以免产生强噪声。** 彩色模式不支持随盘文件、模拟写入或断点续写。默认封盘后抽检 180 个扇区。要核对整条图案轨，请勾选「刻录后读回校验图案（较慢）」。

- Keep the whole package together, including the manifest, composited artwork, WAV files in track order and any standard-mode attachments or color master. A color master may approach 850 MB. Move the directory as a unit and avoid replacing individual files.
- Select a recorder and a supported speed. Check the blank disc and review the confirmation. Cancel if the mode, order or capacity is wrong. A pending standard test write cannot turn into a real burn when you switch modes.
- **Color CD Extra requires a blank CD-R and a RAW 96 recorder. Disable autoplay. Never play or rip the artwork data track as audio because it can produce loud noise.** Color mode has no attached files, simulation or resume. By default the app samples 180 sectors after finalizing the disc. For a full check, select “Read the picture back and verify it after burning (slower)”.

#### 8.2.6 标准模式的断点续写与校验 / Resume and verify in standard mode

##### 中文

仅标准 CD Extra 支持此操作。如果图案部分刻到一半中断（超时、光驱断开等），程序会留下一个刻录断点。把**同一张盘**留在或放回刻录机，点“图案断点续写 / 校验…”，选择对应的断点，确认后开始：

- 程序先核对原盘和已经写入的部分，确认一致后只续写缺失的部分，然后读回校验整条图案轨。
- 盘已经封盘时，只做只读校验，不再写入。

刻录断点如果在“设置 → 清理”里删除了，就不能再续写。

##### English

Only standard CD Extra supports this operation. If the picture part stops halfway (a timeout, the drive disconnecting and so on), the app keeps a checkpoint of the interrupted burn. Leave or put **the same disc** in the recorder, click "Resume / verify the picture…", choose the matching checkpoint and confirm:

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
| CD Extra 日志 | 主窗口记录的 CD Extra 导出、检查和刻录日志。 |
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
| CD Extra logs | Saved CD Extra export, media check and burn logs from the main window. |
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
- 标准 CD Extra 可先用“模拟写入”确认光驱支持。彩色 RAW 96 没有模拟或断点续写。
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
| 无法写入 CD-TEXT 或指定停顿 | 检查光驱的 SAO 支持。若程序提供继续选项，确认是否愿意放弃 CD-TEXT 或改为 2 秒停顿。要保留原设置，请取消并更换支持相应功能的刻录机。 |
| 音乐占用空间过多 | 缩短播放列表或移除随盘文件。只需要图案时，在「设计」页关闭 CD Extra。 |
| 音乐标红 | 找不到文件时，双击该曲名或选中后按 Enter 选择文件。文件仍在时，检查读取权限、格式与 Windows 解码器。 |
| 美区专辑匹配错误 | 对照版次、曲目数与曲序。可仅勾选匹配项，或回到设计页手动填写。 |
| CD Extra 写入中断 | 标准模式可在同一张盘上检查续写条件（见 8.2.6 节）。彩色 RAW 96 不支持断点续写，切勿强行追加。 |
| 用别的软件刻出的 CD 图案有重影 | 用 cdrecord 刻 WAV 或 RAW 音轨时不要加 `-swab`；用 ImgBurn 时打开 `.cue` 文件。不要把 RAW 改名当 WAV 用，需要重新生成。 |
| 用别的软件刻 CD Extra，图案转了一个角度 | 第 2 区段的实际起点和生成时用的不一样。按第 7 节填写“实测第 2 区段起点 LBA”后重新生成。 |
| 点了“检查更新”提示有新版本 | 那是上游项目的版本，不是本分支的（见第 10 节）。 |
| 程序会联网吗 | 只有两种情况：你在“关于”页点“检查更新”；你在设计页点在线查找并在确认卡片上同意。程序不上传文件，不收集使用数据。 |
| 最近工程打不开 | 工程文件被移动或删除了。用“打开工程”重新找到它，或把这一项从列表中移除。 |
| WinUI 版无法启动 | 确认已经安装 Windows App Runtime 2.7（x64）。 |

### English

**Before you burn**

- Burning inside the app is experimental. Try it first on cheap discs you can afford to lose.
- Leave the write speed on the default automatic (lowest speed) setting.
- Standard CD Extra supports a test write on compatible recorders. RAW 96 color burning cannot be simulated or resumed.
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
| The drive cannot write CD-TEXT or the requested gaps | Check SAO support. If offered, decide whether to omit CD-TEXT or use two-second gaps. To keep the current settings, cancel and choose a compatible recorder. |
| The music takes too much space | Shorten the playlist or remove attached files. For artwork alone, turn off CD Extra in Design. |
| A track is marked in red | For a missing file, double-click the track name or select the row and press Enter to choose its file. If the file is still there, check permissions, format and Windows decoder support. |
| The wrong US album is shown | Check the edition, track count and order. Choose only matching items or edit the fields in Design. |
| A CD Extra burn was interrupted | In standard mode, keep the same disc and check whether it can resume (section 8.2.6). Color RAW 96 cannot resume. Do not append to the interrupted disc. |
| A CD burned with other software shows a double image | With cdrecord, burn the WAV or RAW track without `-swab`; with ImgBurn, open the `.cue` file. Do not rename a RAW file to WAV; generate it again. |
| A CD Extra burned with other software has a rotated picture | Session 2 really starts at a different address from the one used for generation. Fill in "Measured session 2 start LBA" as described in section 7 and generate again. |
| "Check for updates" reports a new version | That is the upstream project's version, not this fork's (see section 10). |
| Does the app go online? | Only in two cases: you click "Check for updates" on the About page; or you start an online lookup in Design and agree on the confirmation card. The app uploads no files and collects no usage data. |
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
| CD Extra 数据包 | 「导出数据包…」时所选目录下的新子目录。 |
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
| CD Extra packages | A new subdirectory of the folder chosen with “Export package…”. |
| Settings, the recent-projects list, custom presets | `%LOCALAPPDATA%\DiscImageStudio` |
| Music conversion cache | `%LOCALAPPDATA%\DiscImageStudio\MusicCache` |
| CD Extra history logs | `%LOCALAPPDATA%\DiscImageStudio\CDExtra\Logs` |
| CD Extra interrupted-burn checkpoints | `%LOCALAPPDATA%\DiscImageStudio\CDExtra\Recovery` |
| Preview cache | The "Cache location" under "Settings → Storage"; the folder actually in use is shown in the "Cache" card on that page. |

"Settings → Storage → Open app data folder" opens `%LOCALAPPDATA%\DiscImageStudio` directly. The WPF and WinUI editions share this folder. Use "Settings → Clean up" to free space; whether this data is deleted on uninstall is your choice in the uninstaller (see section 2.4).
