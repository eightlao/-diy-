using HarmonyLib;
using HextechRunes;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;

namespace HextechRunesrzdiy220;

/// <summary>
/// 本体「升级：吊杀」给目标施加独立的 HextechHangPower（全伤害倍率），但目标身上已有的原版 HangPower（例如队友或获得符文前的吊杀）
/// 只作用于吊杀牌本身。于是有原版层数时，吊杀牌吃到 原版×Hextech，其他伤害只吃到 Hextech，看起来就是「升级吊杀不生效/倍率不对」。
/// 这里在原版 HangPower 之上补齐：非吊杀来源的伤害额外乘上目标现有 HangPower 层数；吊杀牌本身已由 HangPower 结算，不重复乘。
/// 不改动、不移除原版 HangPower，其他玩家与未持符文的吊杀保持原逻辑。
/// </summary>
[HarmonyPatch(typeof(HextechHangPower), nameof(HextechHangPower.ModifyDamageMultiplicativeCompat))]
[PackPatch("shared.hang-all-damage-vanilla-stacks", "升级：吊杀：已有的原版吊杀层数也计入全伤害倍率")]
internal static class HangAllDamageCompatPatch
{
	[HarmonyPostfix]
	private static void Postfix(Creature? target, CardModel? cardSource, ref decimal __result)
	{
		if (__result <= 1m || target == null)
		{
			return;
		}

		__result = HangAllDamageCompat.ResolveMultiplier(__result, target.GetPowerAmount<HangPower>(), cardSource is Hang);
	}
}

internal static class HangAllDamageCompat
{
	/// <summary>
	/// current 是 HextechHangPower 自己算出的倍率；vanilla 是目标身上原版 HangPower 的层数（0 表示没有）。
	/// 吊杀牌由原版 HangPower 自己的乘区结算，这里只补非吊杀来源；原版 HangPower 要大于 1 才构成额外倍率。
	/// </summary>
	internal static decimal ResolveMultiplier(decimal current, int vanilla, bool cardSourceIsHang)
	{
		if (current <= 1m || cardSourceIsHang || vanilla <= 1)
		{
			return current;
		}

		return current * vanilla;
	}
}
