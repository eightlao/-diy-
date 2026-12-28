using System.Reflection;
using HextechRunes;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

namespace HextechRunesrzdiy220;

/// <summary>
/// 欧洛巴斯之触兼容：手摇鼓（RzdiyDamaruRelic）是 Starter 稀有度的 HextechRelicBase，但未登记为玩家符文/锻造器/商店遗物/敌方展示遗物，
/// 上游 <c>HextechCatalog.IsHextechCustomRelic</c> 识别不到它。先由 150 移除初始遗物、或玩家初始遗物已不在时，欧洛巴斯会把手摇鼓误当角色初始遗物换成头环。
/// 这里只在欧洛巴斯的 Starter 识别处把手摇鼓视为海克斯 Starter，并在挑选“真正初始遗物”时跳过它；不改动全局 IsHextechCustomRelic，避免影响检视/图鉴等其它界面判断。
/// </summary>
[HarmonyPatch]
[PackPatch("shared.orobas-damaru-filter.is-custom-starter", "欧洛巴斯之触：手摇鼓兼容", Hexes = [typeof(RzdiyHex150Rune), typeof(RzdiyHex009Rune)], Optional = true)]
internal static class OrobasDamaruIsCustomStarterPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? Target() => HextechInternals.IsHextechCustomStarterRelic;

	[HarmonyPostfix]
	private static void Postfix(RelicModel relic, ref bool __result)
	{
		if (relic is RzdiyDamaruRelic)
		{
			__result = true;
		}
	}
}

/// <summary>欧洛巴斯之触兼容：查找真正角色初始遗物时跳过未登记的手摇鼓；没有其它非海克斯初始遗物时返回 null（事件/发放会跳过替换）。</summary>
[HarmonyPatch]
[PackPatch("shared.orobas-damaru-filter.find-character-starter", "欧洛巴斯之触：手摇鼓兼容", Hexes = [typeof(RzdiyHex150Rune), typeof(RzdiyHex009Rune)], Optional = true)]
internal static class OrobasDamaruFindStarterPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? Target() => HextechInternals.FindCharacterStarterRelic;

	[HarmonyPostfix]
	private static void Postfix(Player player, ref RelicModel? __result)
	{
		if (__result is not RzdiyDamaruRelic)
		{
			return;
		}

		// 与上游 FindCharacterStarterRelic 同口径，额外把手摇鼓排除；避免把非海克斯 Starter 遗物当作角色初始遗物。
		__result = player.Relics.FirstOrDefault(static relic => relic.Rarity == RelicRarity.Starter
			&& relic is not RzdiyDamaruRelic
			&& !HextechRunesApi.IsHextechRelic(relic));
	}
}
