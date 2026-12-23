# 海克斯大乱斗：弱智diy拓展包（180 海克斯）· 可编译源码快照

这是「弱智DIY海克斯」的最新可编译完整源码快照（2026-12-23），基于官方 **HextechRunes 0.11.0**，目标游戏版本 **0.115.0**。

- 上游：<https://github.com/s1f102500012/HextechRunes>（tag `HextechRunes-v0.11.0`，commit `c9f7e1eab14b3ba58b6d3078742024a9cf20eef6`，MIT License）
- 本快照的 Steam 创意工坊物品：`3860293757`（海克斯大乱斗：弱智diy拓展包，public）
- 内容：180 海克斯 = 31 个重制海克斯 + 136 条玩家海克斯 + 13 条敌方海克斯；另含 10 张自定义卡牌与 4 个临时力量。
- 不要与旧改版本体一起启用；需要官方 HextechRunes 0.11.0（0.115.0 变体）。

## 目录

| 目录 | 内容 |
| --- | --- |
| [`HextechRunes/`](HextechRunes/) | 官方 HextechRunes 0.11.0 本体源码、资源、测试与工具 |
| [`HextechRunesSponsorPack/`](HextechRunesSponsorPack/) | 官方 SponsorPack 源码（快照附带） |
| [`HextechRunesrzdiy180/`](HextechRunesrzdiy180/) | **弱智diy拓展包**：源码、assets、loader、workshop 与 110 个 validator；最新说明见其 README |
| [`release/HextechRunesrzdiy180_0.11.0.zip`](release/HextechRunesrzdiy180_0.11.0.zip) | 最新可安装的 0.11.0 发行 zip（与工坊上传内容一致的三文件包） |
| [`BUILD_WINDOWS.md`](BUILD_WINDOWS.md) | Windows 下从 clean snapshot 编译的实测步骤 |
| [`docs/GitHub_无梯子上传方案.md`](docs/GitHub_无梯子上传方案.md) | 之后不用 VPN 也能上传本库的方法（GitHub SSH over 443，已实测可达） |
| [`README_UPSTREAM.md`](README_UPSTREAM.md) | 上游原 README（保留说明） |

## 公开与复制状态

- 本仓库是 **public**；任何人可以浏览、下载 zip、clone、fork（`allow_forking=true`）。
- 已开启 **is_template=true**：可以直接点 **Use this template** 创建自己的副本，也可以 Fork。
- 普通公众 **没有写权限**；不能直接 push 或修改本仓库。修改请通过 Issue / Pull Request（或 fork 后提交 PR）。
- owner 为 `eightlao`；上游 HextechRunes 作者 `s1f102500012` 已加入 Collaborators（write，协作例外）。

## 编译

见 [BUILD_WINDOWS.md](BUILD_WINDOWS.md)。要点：.NET 9 SDK + 本机游戏 0.115.0 的 `data_sts2_windows_x86_64` 目录，不随仓库分发游戏程序集。

已在 2026-12-23 的 clean snapshot 上实际执行并通过：

```powershell
dotnet build HextechRunes/src/HextechRunes.csproj -c Release -p:HextechSts2Target=0.115.0 -p:GameDataDir="<你的 0.115.0 data_sts2_windows_x86_64 目录>"
dotnet build HextechRunesrzdiy180/src/HextechRunesrzdiy180.csproj -c Release -p:HextechSts2Target=0.115.0 -p:GameDataDir="<同一目录>"
```

## 本次快照相对上游的说明

- `HextechRunes/` 采用官方 0.11.0 源码；`HextechRunesrzdiy180/` 是本包的全部源码、资源与校验器。
- 修过 `HextechRunesrzdiy180/src/HextechRunesrzdiy180.csproj` 的 `ProjectReference` 相对路径（`../HextechRunes` → `../../HextechRunes`），使干净检出可直接 dotnet build。
- 本仓库不包含 `bin/`、`obj/`、`.build/`、`.pck` 中间产物（发行 zip 单独放在 `release/`）。
- 详细更新见 [`HextechRunesrzdiy180/README.md`](HextechRunesrzdiy180/README.md) 的 v4.23（含 round155/156）及更早记录。

## 2026-12-23 晚间更新（round155–156）

- **数值/文本**：炸弹人（玩家）改为每回合结束获得 1 层炸弹；有形幸运名称改「有形幸运」、金币底线 400；分裂金币 8%→12%；撵轧「所有人」→「所有玩家」。
- **冠军腰带**：描述按 E32 同步为「每当你给予1层易伤时，会再附带1层虚弱」。
- **你强化不过我**：改为所有玩家 +2 敏捷；归类改为联机专属（`IsNetworkMultiplayer`，并加入跨角色联机专属清单）。
- **清仓大甩卖**：普通稀有度货物折扣改为 80%（`DiscountMultiplier=0.2m`）。
- **奥斯提**：003 临时敏捷/荆棘、047/048 力量改遍历 `combatState.Allies`（含 Osty 等宠物）；003 临时敏捷补宠物到期清理；127/133 原本已覆盖。
- **多人 state divergence 修复**：025 瓦库的藏品 `SavedActiveActIndex` 的 `SaveIfNotTypeDefault` 在 Act0 会把值 0 当 int 默认值省略，导致两端 -1/0 不同步；改 `SaveIfNotPropertyDefault`，旧档推断不回写；同型 稀世珍宝/069 坐标字段也一并修。
- 完整记录见 [`HextechRunesrzdiy180/README.md`](HextechRunesrzdiy180/README.md) 的 v4.22–v4.23 条目；`release/` 内 zip 与最新工坊内容一致。

## 许可与署名

上游 HextechRunes 与 SponsorPack 沿用原项目 **MIT License**（见 [LICENSE](LICENSE) 与 [CONTRIBUTORS.md](CONTRIBUTORS.md)）。原作者 Natsuki 与全部贡献者署名保留；本拓展包的新增内容在同一 MIT 许可下提供。
