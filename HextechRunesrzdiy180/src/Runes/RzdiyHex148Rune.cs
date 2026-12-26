using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>「升级：钢笔尖」（通用）：拾起时获得一个钢笔尖。你的钢笔尖触发频率改为每一次攻击后，下一次攻击伤害翻倍。</summary>
public sealed class RzdiyHex148Rune : PackHexRune
{
	private const int AttacksPerTrigger = 1;

	// 原版计到 9 后，下一次攻击归零并翻倍。
	private const int AttacksBeforeVanillaTrigger = 9;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.GetRelic<PenNib>() != null)
		{
			return;
		}

		Flash();
		RelicModel penNib = ModelDb.Relic<PenNib>().ToMutable();
		SaveManager.Instance.MarkRelicAsSeen(penNib);
		await RelicCmd.Obtain(penNib, Owner);
	}

	/// <summary>计到第 1 次攻击（每一次攻击）就把计数推到 9，后面的归零和翻倍仍由原版完成。</summary>
	[HarmonyPatch(typeof(PenNib), nameof(PenNib.NotifyAttackPlayed))]
	[PackPatch("rune.rzdiy-148.pen-nib-interval", "升级：钢笔尖", Hexes = [typeof(RzdiyHex148Rune)])]
	private static class PenNibIntervalPatch
	{
		[HarmonyPostfix]
		private static void Postfix(PenNib __instance)
		{
			if (__instance.AttacksPlayed is >= AttacksPerTrigger and < AttacksBeforeVanillaTrigger
				&& __instance.Owner.GetRelic<RzdiyHex148Rune>() != null)
			{
				VanillaMembers.SetPenNibAttacksPlayed?.Invoke(__instance, [AttacksBeforeVanillaTrigger]);
			}
		}
	}
}
