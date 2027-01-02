# 海克斯大乱斗：弱智 diy 拓展包

《杀戮尖塔 2》模组《海克斯大乱斗》（HextechRunes）的拓展包源码，附带编译所需的本体源码快照。

- 游戏版本：**0.115.0**
- 前置：官方 **HextechRunes 0.11.0**（0.115.0 变体），不要与旧的改版本体一起启用
- 内容：220 个海克斯（194 个玩家海克斯、26 个敌方海克斯）、26 张卡牌、1 个遗物
- 创意工坊：[3860293757](https://steamcommunity.com/sharedfiles/filedetails/?id=3860293757)

## 目录

| 目录 | 内容 |
| --- | --- |
| [`HextechRunesrzdiy220/`](HextechRunesrzdiy220/) | **拓展包本身**：源码、资源、测试、工具和工坊文件。结构与开发约定见其 [README](HextechRunesrzdiy220/README.md)，更新内容见 [CHANGELOG](HextechRunesrzdiy220/CHANGELOG.md) |
| [`HextechRunes/`](HextechRunes/) | 上游本体 0.11.0 的源码快照，只供编译引用，不在这里修改 |
| [`HextechRunesSponsorPack/`](HextechRunesSponsorPack/) | 上游赞助者拓展包的源码快照 |
| [`release/`](release/) | 可直接安装的最新版（0.1.67）发行包；历史版本在 [`旧版本/`](旧版本/) |
| [`BUILD_WINDOWS.md`](BUILD_WINDOWS.md) | Windows 编译步骤 |
| [`docs/`](docs/) | [模组设计哲学](docs/模组设计哲学.md)、上传方法与上游迁移记录 |
| [`README_UPSTREAM.md`](README_UPSTREAM.md) | 上游原 README |

上游仓库为 [s1f102500012/HextechRunes](https://github.com/s1f102500012/HextechRunes)，快照取自标签 `HextechRunes-v0.11.0`（`c9f7e1ea`）。

## 编译

需要 .NET 9 SDK 和本机的 0.115.0 游戏文件，步骤见 [BUILD_WINDOWS.md](BUILD_WINDOWS.md)。游戏程序集不随仓库分发。

## 参与修改

本仓库公开，可以直接下载、Fork 或用 **Use this template** 建立副本；修改请提交 Issue 或 Pull Request。

## 旧版本

重构前 0.11.0 的发行包与源码快照在 [`旧版本/`](旧版本/README.md)，不要再用于最新联机对局。

## 许可与署名

上游 HextechRunes 与 SponsorPack 沿用原项目 **MIT License**（见 [LICENSE](LICENSE) 与 [CONTRIBUTORS.md](CONTRIBUTORS.md)）。原作者 Natsuki 与全部贡献者署名保留；本拓展包的新增内容在同一 MIT 许可下提供。
