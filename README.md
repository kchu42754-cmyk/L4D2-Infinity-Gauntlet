# 《求生之路 2》无限手套 · 全地图音效

**[下载 Windows 一键安装器 ↓](https://github.com/kchu42754-cmyk/L4D2-Infinity-Gauntlet/releases/latest/download/cg_gauntlet_audio_setup.exe)**　·　[查看发布记录和校验值](https://github.com/kchu42754-cmyk/L4D2-Infinity-Gauntlet/releases/latest)

配合 Steam 创意工坊的「无限手套（替换警棍）」使用。主包提供模型、动作和基础音效，安装器补齐检视、六石归位、响指等 16 段声音。音频库不依赖单张地图的声音表。

## 第一次安装

1. 在创意工坊订阅手套主包，完全退出《求生之路 2》。
2. 打开 `cg_gauntlet_audio_setup.exe`，确认游戏目录，点 **一键安装**。如果没有自动找到游戏，点「选择游戏」，选中 `left4dead2.exe`。
3. 启动游戏，在「附加内容」里启用手套。拿起警棍（Tonfa），右键推击试听响指。把准星停在附近能捡起的武器上，听六颗宝石依次归位。

适用于 Windows 10 / 11 的 Steam 版。已有全地图音频库且声音正常，可以跳过安装。联机时，每个想听到完整音效的玩家都需要在自己电脑上装一次。

![全地图音效安装步骤与安装器界面](docs/install.png)

## 修复与卸载

| 遇到的情况 | 怎么处理 |
| --- | --- |
| 游戏更新后检视或响指没声音 | 退出游戏，重开安装器，点 **检查并修复**。 |
| 手套没有替换警棍 | 确认主包已启用，并且只启用一份警棍替换。全地图音频库不会改变武器刷新。 |
| 单人正常，进服后异常 | 确认服务器或模式是否允许客户端模组。 |
| 想卸载 | 退出游戏，重开安装器，点 **卸载音频库**。若要同时移除主包，再到工坊取消订阅。 |

## 文件与源码

安装器内置音效，运行时不联网。写入前会把配置备份到游戏根目录的 `cg_gauntlet_backups`。程序只调整 `left4dead2/gameinfo.txt` 中属于手套的加载项，并将音频库放在游戏根目录的 `cg_gauntlet_audio`。卸载时移除加载项，旧音频库移入备份目录。

- 当前安装器未做数字签名。可对照[发布文件的 SHA-256](https://github.com/kchu42754-cmyk/L4D2-Infinity-Gauntlet/releases/latest/download/SHA256SUMS.txt) 核对下载内容。
- 想自己安装，可用[手动安装包](https://github.com/kchu42754-cmyk/L4D2-Infinity-Gauntlet/releases/latest/download/cg_gauntlet_audio.zip)，内含安装说明。两种方式任选一种。
- 想检查或编译程序，请查看 [C# 源码](https://github.com/kchu42754-cmyk/L4D2-Infinity-Gauntlet/tree/main/installer)。在有 .NET Framework 4.8 的 Windows 上运行 `installer/build.cmd` 即可构建。

手套主包与封面素材仅限非商业使用。详见[素材来源与署名](installer/credits.txt)及 [Hevko 许可](installer/license_hevko.txt)。
