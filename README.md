# Disc Image Studio

**简体中文** · [English](README.en.md)　|　[中文用户手册](docs/USER-MANUAL.md) · [User manual](docs/USER-MANUAL.en.md) · [首次刻录](docs/USER-MANUAL.md#start) · [模式对照](docs/USER-MANUAL.md#modes) · [常见问题](docs/USER-MANUAL.md#faq)

在 CD、DVD 或单层蓝光盘的数据面刻出可见图案。想把音乐和彩色图案放在同一张 CD-R 上，可在「设计」中启用 CD Extra，添加音乐，再勾选「彩色刻录」。

这里是 [JiaFeiMiao-K-Cat/DiscImageStudio](https://github.com/JiaFeiMiao-K-Cat/DiscImageStudio) 的个人衍生分支，由 NCC-1701-A 维护。下列版本是本手册对应的 Windows x64 构建，不代表上游发布或官方认可。本次只更新文档和图片，未发布这些构建的安装包或对应开发源码。

| 版本 | 选择依据 |
| --- | --- |
| WPF 11.2.6 | 分栏设计与步骤导航，自带 .NET |
| WinUI 10.1.28 | WinUI 3 原生控件，另需 Windows App Runtime 2.7 x64 |
| Classic 1.0.4 | 经典 WPF 布局，独立预览入口，自带 .NET |

三版共享图案和刻录算法。参阅[安装与运行要求](docs/USER-MANUAL.md#editions)。

![彩色 CD Extra 设计界面，中央为原图，右侧为处理后缩略图](docs/images/manual/zh-cdextra-design.png)

## 选择工作流

- [标定](docs/USER-MANUAL.md#cal)与[设计](docs/USER-MANUAL.md#design)　用盘片照片修正几何，保存预设。明暗遮罩显示可绘制区域，预览显示分区。
- [普通图案和随盘文件](docs/USER-MANUAL.md#regular)　普通彩色 CD 使用 CD-DA 图案轨。数据 CD 只配黑白图案。部分 DVD 和蓝光模式可同时放文件和彩色图案。
- [CD Extra](docs/USER-MANUAL.md#82-cd-extra)　编辑曲序、停顿和 CD-TEXT，可读本地标签或查询美区 Apple Music。标准模式用 Mode 1 图案会话，可带附件。
- [直接刻录](docs/USER-MANUAL.md#burn)或[离线导出](docs/USER-MANUAL.md#export)　无需先导出。已有成品可直接从主页进入「刻录 → 导入刻录文件…」，[选择 WAV、历史 RAW、受支持的单轨 CUE/BIN、ISO 或完整包清单](docs/USER-MANUAL.md#import)，随时切回当前工程。

> [!WARNING]
> 实刻具有实验性。彩色 CD Extra 先写音乐和可选文字，再用 RAW 96 写 RGBK 图案，需要兼容刻录机与空白 CD-R。不支持附件、模拟或续写。默认抽检 180 个扇区，可选整轨校验。仍有偏色和播放器兼容风险，参阅[打光与观察](docs/USER-MANUAL.md#light)。

> [!CAUTION]
> 图案音轨可能产生强噪声。关闭自动播放，禁止试听、提取播放或再加工。只播放音乐轨。

## 验证与反馈

三版均核对了离线写入流、模拟设备和程序包。未据此确认实盘颜色或特定设备兼容性。请用可报废的测试盘，按[反馈清单](docs/USER-MANUAL.md#faq)在[本分支 Issues](https://github.com/NCC-1701-A/DiscImageStudio/issues)提供脱敏日志、复现步骤和环境。安全问题按[安全政策](SECURITY.md)私下报告。

[隐私说明](PRIVACY.md) · [授权说明](LICENSE-NOTICE.md) · [第三方声明](THIRD-PARTY-NOTICES.txt)

## 许可证

项目采用 [GNU GPL v3.0 or later](LICENSE)（`GPL-3.0-or-later`）。CD 交织实现包含从 CDImage 移植并修改的代码，整体分发沿用兼容的 GPL 授权；分发二进制或修改版时须遵守对应源代码等要求。第三方字体与组件遵循各自许可证，详见 [授权说明](LICENSE-NOTICE.md) 和 [第三方声明](THIRD-PARTY-NOTICES.txt)；应用"关于"页也可离线查看完整文本。

## 致谢

感谢 [arduinocelentano 的 CDImage 项目](https://github.com/arduinocelentano/cdimage)，它展示了通过生成 CD 音轨在盘面形成可见图像的方法。本项目的 CD 交织实现由其相关代码移植并继续修改，CD 盘面绘图思路也受其启发。CDImage 原作者及贡献者的工作为本项目提供了重要基础。
