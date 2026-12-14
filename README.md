# ARK · DLSS 帧生成安装器

给《方舟：生存飞升》Steam Windows 单机玩家使用的第三方安装工具。自动定位 Steam 游戏库，下载并校验 [sdli1995 的 dlssg_for_sm86 0.4.2](https://github.com/sdli1995/dlssg_for_sm86/releases/tag/0.4.2)，支持一键安装、校验补齐和卸载。

**[下载安装器 · Windows x64](https://github.com/weq060601-coder/ark-dlssg/releases/download/v1.0.0-beta.1/ARK-DLSSG-Setup.exe)**　[版本说明与 SHA-256](https://github.com/weq060601-coder/ark-dlssg/releases/tag/v1.0.0-beta.1)

> 公开测试版。仅面向离线单机。请勿在联机、反作弊或受保护的游戏环境中使用。此工具由社区独立制作，与 NVIDIA、游戏开发商和上游项目均无隶属关系。安装器未经代码签名。

## 玩家的操作步骤

1. 退出方舟，等 Steam 更新或文件校验完成。
2. 打开 `ARK-DLSSG-Setup.exe`。确认游戏目录，点 **一键安装**。如果未找到，请选择包含 `ShooterGame` 的游戏根目录。
3. 等待下载和校验完成，关闭安装器。在游戏图形设置中开启帧生成，选择游戏实际提供的倍率。

**网络不稳定时**，可以手动下载[原作者 0.4.2 发布页](https://github.com/sdli1995/dlssg_for_sm86/releases/tag/0.4.2)中的 `dlssg-release-0.4.2-x64.zip`，保持文件名不变，无需解压，把它放在安装器旁边再运行。已有 ZIP 时优先离线校验。校验不通过时安装器会停止。

## 适用条件和默认设置

- 面向 RTX 20 / 30 系列、Windows x64、DirectX 12。请参阅[上游 0.4.2 安装说明](https://github.com/sdli1995/dlssg_for_sm86/blob/0.4.2/docs/INSTALL.md)，确认 NVIDIA 驱动 R580 或更新版本、硬件加速 GPU 计划和游戏内帧生成支持。安装器不会修改系统设置。
- 固定使用 0.4.2。全新安装默认使用 DLSS 帧生成，`Optimized=1`，超分替换保持关闭。仅将上游默认的 `MaxGeneratedFrames` 从 3 调为 5，即每个真实帧最多配 5 个生成帧。**6× 为设置上限，不能保证游戏提供该选项或实测帧率提升 6 倍。**
- 已有 `dlssg_sm86.ini` 会原样保留。已有完全匹配的文件会跳过。遇到其他版本或来源不明的同名 DLL 时停止，请先用原来的工具检查冲突。
- 首次联网安装需下载约 86 MiB。安装器在游戏盘暂存，建议留出至少 400 MiB。卸载时先退出方舟，再打开同一个 EXE，点击 **卸载补丁**。
- 仅移除本工具添加且校验一致的文件。保留安装前已有的组件、自定义配置、日志及空目录。已通过其他工具安装整套组件时，仍需使用原工具卸载。安装记录 `ARK-DLSSG-0.4.2.files` 位于游戏的 `ShooterGame\Binaries\Win64`，请勿单独删除。
- 不安装汉化、PvE、地图、天气或存档管理插件，不修改游戏主程序、存档或 Steam 启动参数。游戏更新后如遇异常，请先卸载并核对兼容性。

## 来源和校验

帧生成组件由 [sdli1995/dlssg_for_sm86](https://github.com/sdli1995/dlssg_for_sm86) 提供。本仓库与发行附件仅包含方舟安装工具相关内容，未打包第三方 DLL 或游戏资源。第三方组件各自适用的条款见[上游声明](https://github.com/sdli1995/dlssg_for_sm86/blob/0.4.2/THIRD_PARTY_NOTICES.txt)及原版 ZIP 中的许可文件。

安装器使用固定 GitHub Release 资源，校验 ZIP 大小及 SHA-256 后，仅读取指定的 8 个文件，逐项校验后再写入。原版 ZIP 的 SHA-256 为

`492bbd0c8429af27cf74dabcd51f733c56993d0e2ccf176c503c19ef090b2133`

## 构建与验证

在 Windows x64 上使用 .NET Framework 4.8，运行以下 PowerShell 命令。第一条构建安装器和测试工具，后两条分别进行离线和联网测试。

```powershell
.\Build.ps1
.\dist\Verify.exe .\dlssg-release-0.4.2-x64.zip
.\dist\Verify.exe --online
```

测试只在 dist 下的模拟 Steam 库写入测试文件，不会启动游戏。测试会在本地生成带游戏路径的界面预览，请勿上传。安装流程验证不代表特定显卡的游戏性能或稳定性测试。
