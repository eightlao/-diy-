# Windows 编译指南（2026-12-23 实测）

这是干净检出本快照后的最小可编译步骤。已验证：先 build 官方本体，再 build 弱智diy扩展包，**0 error**。

## 环境

- Windows x64、.NET 9 SDK（`dotnet --version` 能看到 9.x）。
- 安装并拥有 **Slay the Spire 2 0.115.0**。把下面路径换成你的 `data_sts2_windows_x86_64`（示例：`D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64`）。
- 该目录需有 `sts2.dll`、`GodotSharp.dll`、`0Harmony.dll`、`Steamworks.NET.dll`。**游戏程序集不随仓库分发**；没有游戏请自行准备同版本引用目录。

## 编译命令（PowerShell，在仓库根目录）

```powershell
$game = "D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64"
dotnet build HextechRunes/src/HextechRunes.csproj -c Release -p:HextechSts2Target=0.115.0 -p:GameDataDir="$game"
dotnet build HextechRunesrzdiy180/src/HextechRunesrzdiy180.csproj -c Release -p:HextechSts2Target=0.115.0 -p:GameDataDir="$game"
```

- 第一条编译官方本体，第二条编译 `hextechRunesrzdiy180`（它的 csproj 用 ProjectReference 引用本体）。
- 产物在各自 `src/bin/Release/net9.0/` 下；`HextechRunesrzdiy180.dll` 即弱智diy扩展包代码。
- 不要把 `HextechSts2Target` 留空：本体默认 0.111.0，0.115.0 必须显式传入。
- 如果只编译扩展包，也会自动构建它引用的本体项目。

## 本快照已做的编译修正

- `HextechRunesrzdiy180/src/HextechRunesrzdiy180.csproj` 原 ProjectReference 写的是 `../HextechRunes/src/HextechRunes.csproj`（从 `src/` 出发指向不存在的路径）；已改为 `../../HextechRunes/src/HextechRunes.csproj`，并实测 clean build 通过。
- 其余构建配置沿用官方 `Directory.Build.targets`。

## 说明

- 本仓库只验证了 **C# 可编译**；PCK 资源打包仍需 Godot（本快照未附游戏/Godot）。直接安装请用 `release/HextechRunesrzdiy180_0.11.0.zip`。
- 测试：`HextechRunes/tests/HextechRunes.Tests` 需要 `GameDataDir` 并带测试目标；本快照不声称已在新机器跑全部测试。
