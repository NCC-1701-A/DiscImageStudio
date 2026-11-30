# Security Policy

## 支持的版本 / Supported versions

| 版本 | 分支 | 是否接收安全修复 |
| --- | --- | --- |
| 11.1.x（WPF） | `main` | 是 |
| 10.1.x（WinUI 测试版） | `winui/10.1` | 是 |
| 11.1 之前的版本 | — | 否，请升级 |
| 上游 1.x | 上游仓库 | 请向[上游](https://github.com/JiaFeiMiao-K-Cat/DiscImageStudio/security)报告 |

## 报告漏洞 / Reporting a vulnerability

请不要在公开 Issue 中披露可被利用的安全问题。请使用本仓库的 **Security → Report a vulnerability** 私密报告功能，并提供受影响版本、复现步骤和影响范围。问题如果也存在于上游代码，我们会在修复后通知上游。

Please do not disclose exploitable issues in public issues. Use **Security → Report a vulnerability** on this repository and include the affected version, steps to reproduce and impact.

## 范围 / Scope

应用默认不联网，只有两处在用户确认后访问网络：关于页的「检查更新」（GitHub Releases）和 CD Extra 窗口的「在线查找专辑信息」（MusicBrainz、Apple）。应用会解析用户选择的图片、音乐、目录、镜像、工程和刻录包文件，并以管理员身份运行安装和卸载程序。下列问题都应按安全问题处理：

- 文件解析、路径处理、打包清单（`package.cdextra.json`、`packages.json`）或其他不受信任输入；
- 联网查找返回的数据被不安全地使用；
- 安装、卸载或「清理」删除了不属于本程序的文件。
