using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>获得时拿到一个钢笔尖。你的钢笔尖触发频率改为每2次攻击后，下一次攻击伤害翻倍。</summary>
public sealed partial class RzdiyHex148Rune : RzdiyHexBatchRune
{
	private static readonly MethodInfo PenNibAttacksPlayedSetter =
		typeof(PenNib).GetProperty(nameof(PenNib.AttacksPlayed))!.GetSetMethod(nonPublic: true)!;

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		if (Owner.GetRelic<PenNib>() != null)
		{
			return;
		}

		Flash();
		PenNib penNib = (PenNib)ModelDb.Relic<PenNib>().ToMutable();
		SaveManager.Instance.MarkRelicAsSeen(penNib);
		await RelicCmd.Obtain(penNib, Owner);
	}

	// 复用原版 PenNib 的整条触发链：第 2 次攻击后把 AttacksPlayed 顶到 9，下一次攻击的 NotifyAttackPlayed
	// 就会自然进位成 0、设置 AttackToDouble 并造成双倍伤害（原版 10 次一循环改成 2 次一循环）。
	[HarmonyPatch(typeof(PenNib), nameof(PenNib.NotifyAttackPlayed))]
	[PackPatch("rune.rzdiy148.pen-nib-two", "升级：钢笔尖", Hexes = [typeof(RzdiyHex148Rune)])]
	private static class PenNibTwoAttackPatch
	{
		[HarmonyPostfix]
		private static void Postfix(PenNib __instance)
		{
			if (__instance.Owner?.GetRelic<RzdiyHex148Rune>() == null)
			{
				return;
			}

			int attacksPlayed = __instance.AttacksPlayed;
			if (attacksPlayed >= 2 && attacksPlayed < 9)
			{
				PenNibAttacksPlayedSetter.Invoke(__instance, new object[] { 9 });
			}
		}
	}
}
