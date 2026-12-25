# Disc Image Studio

[简体中文](README.md) · **English**　|　[User manual](docs/USER-MANUAL.en.md) · [中文用户手册](docs/USER-MANUAL.md) · [First burn](docs/USER-MANUAL.en.md#start) · [Mode table](docs/USER-MANUAL.en.md#modes) · [FAQ](docs/USER-MANUAL.en.md#faq)

Write visible artwork on the data side of a CD, DVD or single-layer Blu-ray disc. For music and color artwork on one CD-R, enable CD Extra in Design, add your music and select Color Burning.

NCC-1701-A maintains this independent fork of [JiaFeiMiao-K-Cat/DiscImageStudio](https://github.com/JiaFeiMiao-K-Cat/DiscImageStudio). The Windows x64 builds below are documented here without implying upstream release or endorsement. This documentation update includes no installers or development source for these builds.

| Edition | Interface and runtime |
| --- | --- |
| WPF 11.2.6 | Editing panels and step navigation with bundled .NET |
| WinUI 10.1.28 | Native WinUI 3 controls, also requires Windows App Runtime 2.7 x64 |
| Classic 1.0.4 | Traditional WPF layout with separate Preview navigation and bundled .NET |

All three share the same artwork and recording algorithms. See [installation and requirements](docs/USER-MANUAL.en.md#editions).

![Color CD Extra with the original in the center and processed thumbnail on the right](docs/images/manual/en-cdextra-design.png)

## Choose a workflow

- [Calibrate](docs/USER-MANUAL.en.md#cal) and [design](docs/USER-MANUAL.en.md#design). Fit geometry from a disc photograph and save a preset. The mask shows the drawable area. Preview shows the final layout.
- [Standard artwork and files](docs/USER-MANUAL.en.md#regular). Ordinary color CDs use a CD-DA artwork track. Data CDs use monochrome artwork. Selected DVD and Blu-ray modes can combine files with color artwork.
- [CD Extra](docs/USER-MANUAL.en.md#82-cd-extra). Edit order, pauses and CD-TEXT. Read local tags or search the US Apple Music catalog. Standard mode supports attachments in the Mode 1 picture session.
- [Write directly](docs/USER-MANUAL.en.md#burn) or [export for later](docs/USER-MANUAL.en.md#export). No prior export is necessary. From Home, choose **Burn → Import burn files…** for [WAV, legacy RAW, supported single-track CUE/BIN, ISO or a complete package manifest](docs/USER-MANUAL.en.md#import). Switch back to the project when ready.

> [!WARNING]
> Recording is experimental. Color CD Extra writes music and optional text first, then RGBK artwork using RAW 96. It requires a compatible recorder and blank CD-R. Attachments, test writes and resume are unavailable. The default check samples 180 sectors, with full verification available. Color shifts and player incompatibilities remain possible. See [lighting and viewing](docs/USER-MANUAL.en.md#light).

> [!CAUTION]
> Artwork tracks can produce loud noise. Turn off AutoPlay. Never audition, extract for listening or reprocess them. Play only the music tracks.

## Validation and feedback

Offline streams, simulated devices and packages were checked for all three editions. Physical color and compatibility with specific equipment remain unverified. Use expendable media and the [feedback checklist](docs/USER-MANUAL.en.md#faq). Send redacted logs, reproduction steps and environment details to [this fork’s Issues](https://github.com/NCC-1701-A/DiscImageStudio/issues). Report security concerns privately under the [security policy](SECURITY.md).

[Privacy](PRIVACY.md) · [License notice](LICENSE-NOTICE.md) · [Third-party notices](THIRD-PARTY-NOTICES.txt)

## License

This project is licensed under [GNU GPL v3.0 or later](LICENSE) (`GPL-3.0-or-later`). The CD interleaving implementation includes code ported and modified from CDImage, and the project as a whole is distributed under a compatible GPL license. Distributing binaries or modified versions requires compliance with the corresponding-source and other applicable requirements. Third-party fonts and components retain their own licenses; see the [license notice](LICENSE-NOTICE.md) and [third-party notices](THIRD-PARTY-NOTICES.txt). The full texts are also available offline on the app’s About page.

## Acknowledgments

Thanks to [arduinocelentano’s CDImage project](https://github.com/arduinocelentano/cdimage), which demonstrated how to create visible images on a disc surface by generating CD audio tracks. This project’s CD interleaving implementation was ported from its related code and further modified, and the approach to drawing on CD surfaces was also inspired by it. The work of CDImage’s original author and contributors provides an important foundation for this project.
