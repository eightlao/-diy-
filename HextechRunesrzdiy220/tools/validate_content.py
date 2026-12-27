#!/usr/bin/env python3
"""检查登记、文案、图标与版本号是否一致。只需要 Python 3，不需要游戏。

用法：python3 HextechRunesrzdiy220/tools/validate_content.py
"""
from __future__ import annotations

import importlib.util
import json
import re
import sys
from pathlib import Path

PACK = Path(__file__).resolve().parents[1]
REPO = PACK.parent
SRC = PACK / "src"
ASSETS = PACK / "assets"
LOCALIZATION = ASSETS / "localization"
MOD_ID = "HextechRunesrzdiy220"

# 日文正常使用汉字，漏译靠“与中文逐字相同”判断；其余语言里出现汉字就是漏译。
HAN = re.compile(r"[\u3400-\u9fff]")
# 只在译名里引用、确实不需要翻译的内容可以写在这里：(语言, 表, 键)。
UNTRANSLATED_ALLOWED: set[tuple[str, str, str]] = set()


def load_upstream_validator():
    """键集、占位符和标签的检查与本体共用同一份实现。"""
    path = REPO / "HextechRunes" / "tools" / "validate_hextech_content.py"
    sys.dont_write_bytecode = True
    spec = importlib.util.spec_from_file_location("validate_hextech_content", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def read_json(path: Path) -> dict[str, str]:
    def reject_duplicates(pairs):
        keys = [key for key, _ in pairs]
        duplicates = sorted({key for key in keys if keys.count(key) > 1})
        if duplicates:
            raise ValueError(f"{path.name}: 重复的键 {duplicates}")
        return dict(pairs)

    return json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=reject_duplicates)


def model_types(source: str) -> dict[str, set[str]]:
    """按基类把模型分成遗物、卡牌、能力；抽象类不进游戏，不需要文案。"""
    declared = re.findall(r"public (abstract |sealed )(?:partial )?class (\w+) : (\w+)", source)
    parents = {name: base for _, name, base in declared}
    roots = {
        "relics": {"RelicModel", "HextechRelicBase", "HextechSharedCombatVictoryRuneBase", "CardUpgradeRuneBase"},
        "cards": {"CardModel", "HextechOwnerPoolTokenCard"},
        "powers": {"PowerModel"},
    }
    result: dict[str, set[str]] = {table: set() for table in roots}
    for modifier, name, _ in declared:
        base = name
        while base in parents:
            base = parents[base]
        for table, bases in roots.items():
            if base in bases and modifier == "sealed ":
                result[table].add(name)
    return result


def check_localization_keys(errors: list[str], upstream, source: str) -> None:
    """每个会显示的模型都有文案，每条文案都有对应的模型。"""
    types = model_types(source)
    enemy_relics = set(re.findall(r"new\(typeof\((\w+)\), typeof\(\w+EnemyPower\)", source))
    player_relics = set(re.findall(r"Hex<(\w+)>\((?:Silver|Gold|Prismatic)", source))
    invisible_powers = set(re.findall(r"class (\w+) : EnemyHexPower", source))
    # 显式 IsVisibleInternal => true 的敌方海克斯能力（186 生命链接）是玩家可见 BUFF，不算隐藏。
    visible_hex_powers = set(re.findall(r"class (\w+) : EnemyHexPower\n\{(?:(?!\nclass |\npublic ).)*?protected override bool IsVisibleInternal => true", source, re.S))
    invisible_powers -= visible_hex_powers
    invisible_powers |= {
        match.group(1)
        for match in re.finditer(r"class (\w+) : PowerModel(?:(?!\nclass |\npublic ).)*?IsVisibleInternal => false", source, re.S)
    }

    expected: dict[str, set[str]] = {"relics": set(), "cards": set(), "powers": set()}
    for name in types["relics"]:
        entry = upstream.model_id_entry(name)
        expected["relics"] |= {f"{entry}.title", f"{entry}.description"}
        if name in enemy_relics:
            expected["relics"].add(f"{upstream.model_loc_stem(name)}.enemyDescription")
    for name in types["cards"]:
        entry = upstream.model_id_entry(name)
        expected["cards"] |= {f"{entry}.title", f"{entry}.description"}
    for name in types["powers"] - invisible_powers:
        entry = upstream.model_id_entry(name)
        expected["powers"] |= {f"{entry}.title", f"{entry}.description"}

    for unknown in sorted((player_relics | enemy_relics) - types["relics"]):
        errors.append(f"PackCatalog 登记了 {unknown}，但没有找到这个遗物类")

    optional_suffixes = (".flavor", ".smartDescription", ".selectionPrompt")
    for table, keys in expected.items():
        actual = set(read_json(LOCALIZATION / "zhs" / f"{table}.json"))
        for key in sorted(keys - actual):
            errors.append(f"zhs/{table}.json 缺少 {key}")
        for key in sorted(actual - keys):
            entry = key.split(".", 1)[0]
            if key.endswith(optional_suffixes) and f"{entry}.title" in keys:
                continue
            if f'"{key}"' not in source:
                errors.append(f"zhs/{table}.json 的 {key} 没有对应的模型，代码里也没有引用")


def check_translation(errors: list[str], upstream) -> None:
    upstream.validate_localization_key_parity(errors, LOCALIZATION, MOD_ID)
    upstream.validate_localization_format_parity(errors, LOCALIZATION, MOD_ID)
    for table in sorted((LOCALIZATION / "zhs").glob("*.json")):
        source_text = read_json(table)
        for language in sorted(path.name for path in LOCALIZATION.iterdir() if path.is_dir() and path.name != "zhs"):
            for key, value in read_json(LOCALIZATION / language / table.name).items():
                if (language, table.name, key) in UNTRANSLATED_ALLOWED:
                    continue
                if language == "jpn":
                    untranslated = value == source_text.get(key) and len(HAN.findall(value)) > 4
                else:
                    untranslated = bool(HAN.search(value))
                if untranslated:
                    errors.append(f"{language}/{table.name}:{key} 还是中文：{value[:40]}")


def check_icons(errors: list[str], upstream, source: str) -> None:
    """每个遗物都有同名图标，图标目录里没有多余的文件；代码里写的资源路径都存在。"""
    folders = dict(re.findall(rf'public const string (\w+) = "res://{MOD_ID}/([^"]+)";', source))
    referenced = {folders[name] + file for name, file in re.findall(r'PackAssets\.(\w+) \+ "([^"]+)"', source)}
    for path in sorted(referenced):
        if not (ASSETS / path).exists():
            errors.append(f"缺少资源 {path}")

    # 自己声明图标路径的遗物（如手摇鼓）和借用本体图标的敌方展示遗物不按类名找图。
    borrowed = set(re.findall(r"class (\w+) : EnemyHexDisplayRelic", source))
    borrowed |= set(re.findall(r"class (\w+) : \w+\n\{\n(?:(?!\n\}).)*?override string PackedIconPath", source, re.S))
    expected = {f"images/relics/{upstream.model_loc_stem(name)}.png" for name in model_types(source)["relics"] - borrowed}
    actual = {path.relative_to(ASSETS).as_posix() for path in (ASSETS / "images" / "relics").glob("*.png")}
    for path in sorted(expected - actual):
        errors.append(f"缺少图标 {path}")
    for path in sorted(actual - expected - referenced):
        errors.append(f"{path} 没有对应的海克斯")


def check_patches(errors: list[str], source_files: dict[Path, str]) -> None:
    """每个补丁类都有唯一、格式统一的编号，不直接按名字反射私有成员。"""
    owners: dict[str, Path] = {}
    pattern = re.compile(r"^(rune|enemy-hex|map|shared|ui)(\.[a-z0-9]+(-[a-z0-9]+)*){1,3}$")
    allowed = {"PackReflection.cs", "VanillaMembers.cs", "HextechInternals.cs"}
    for path, text in source_files.items():
        for patch_id in re.findall(r'\[PackPatch\(\s*"([^"]+)"', text):
            if patch_id in owners:
                errors.append(f"补丁编号重复：{patch_id}（{owners[patch_id].name}、{path.name}）")
            owners[patch_id] = path
            if not pattern.match(patch_id):
                errors.append(f"{path.name}: 补丁编号 {patch_id} 不符合“类别.对象.作用”的写法")
        if path.name not in allowed and re.search(r"AccessTools\.(Field|Property|PropertyGetter|PropertySetter)\(|Traverse\.", text):
            errors.append(f"{path.name}: 私有成员要在 VanillaMembers 或 HextechInternals 里取")


# 敌方海克斯描述里不得出现“多人按玩家数翻倍”的说明（0.11.9 用户要求从玩家可见文本移除）。
FORBIDDEN_ENEMY_PLAYER_COUNT_HINTS = (
    "每多一名玩家", "每多一个玩家", "In multiplayer", "マルチプレイ", "멀티플레이",
    "En multijoueur", "multijugador", "multijogador", "многопользовательской", "ผู้เล่นหลายคน", "اللعب الجماعي",
)


def check_enemy_hex_wording(errors: list[str]) -> None:
    """敌方海克斯的描述不得含多人数值缩放说明（多人数值缩放仍生效，只是不写给玩家看）。"""
    for path in sorted(LOCALIZATION.glob("*/relics.json")):
        data = read_json(path)
        for key, value in data.items():
            if not key.endswith(".enemyDescription") or not isinstance(value, str):
                continue
            for hint in FORBIDDEN_ENEMY_PLAYER_COUNT_HINTS:
                if hint in value:
                    errors.append(f"{path.parent.name}:{key} 含玩家可见的多人缩放说明：{hint}")


def check_versions(errors: list[str]) -> None:
    manifest = json.loads((ASSETS / f"{MOD_ID}.json").read_text(encoding="utf-8"))
    project = (SRC / f"{MOD_ID}.csproj").read_text(encoding="utf-8")
    project_version = re.search(r"<Version>([^<]+)</Version>", project).group(1)
    target = re.search(r"<HextechSts2Target [^>]*>([^<]+)<", project).group(1)
    if manifest["version"] != project_version:
        errors.append(f"版本号不一致：清单 {manifest['version']}，csproj {project_version}")
    if manifest["min_game_version"] != target:
        errors.append(f"游戏版本不一致：清单 {manifest['min_game_version']}，csproj {target}")


def main() -> int:
    upstream = load_upstream_validator()
    source_files = {
        path: path.read_text(encoding="utf-8-sig")
        for path in sorted(SRC.rglob("*.cs"))
        if not {"bin", "obj"} & set(path.relative_to(SRC).parts)
    }
    source = "\n".join(source_files.values())

    errors: list[str] = []
    check_localization_keys(errors, upstream, source)
    check_translation(errors, upstream)
    check_icons(errors, upstream, source)
    check_patches(errors, source_files)
    check_versions(errors)

    for error in errors:
        print(f"- {error}")
    print(f"未通过：{len(errors)} 处。" if errors else "通过。")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
