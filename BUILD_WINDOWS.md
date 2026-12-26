# Windows 编译指南

## 环境

- Windows x64，.NET 9 SDK（`dotnet --version` 显示 9.x）。
- 本机安装的《杀戮尖塔 2》0.115.0。编译引用它的 `data_sts2_windows_x86_64` 目录，其中要有 `sts2.dll`、`GodotSharp.dll`、`0Harmony.dll`、`Steamworks.NET.dll`。游戏程序集不随仓库分发。

## 编译

在仓库根目录用 PowerShell 执行，把 `$game` 换成自己的路径：

```powershell
$game = "C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64"
dotnet build HextechRunesrzdiy220/src/HextechRunesrzdiy220.csproj -c Release -p:GameDataDir="$game"
```

- 会自动先编译它引用的本体。拓展包默认按 0.115.0 编译，并把同一版本传给本体。
- 产物是 `HextechRunesrzdiy220/src/bin/Release/net9.0/HextechRunesrzdiy220.dll`。
- 单独编译本体时必须写 `-p:HextechSts2Target=0.115.0`，本体的默认目标是 0.111.0。

## 检查

```powershell
python HextechRunesrzdiy220/tools/validate_content.py
dotnet run --project HextechRunesrzdiy220/tests/HextechRunesrzdiy220.Tests -c Release -p:GameDataDir="$game"
```

各项检查的含义见[拓展包 README](HextechRunesrzdiy220/README.md#构建与检查)。

## 打包

发行包由三个文件组成：`HextechRunesrzdiy220.dll`、`HextechRunesrzdiy220.json`（取自 `assets/`）和 `HextechRunesrzdiy220.pck`。PCK 要用 Godot 把 `assets/` 打到 `res://HextechRunesrzdiy220/` 下，仓库里没有附带打包脚本。只想安装的话，直接用 `release/` 里的发行包。
