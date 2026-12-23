namespace HextechRunesrzdiy180;

/// <summary>
/// 回合开始时去除所有格挡，回合结束时获得40格挡，你获得孤注一掷效果（战斗开始时无视人工制品给与，括号内容不显示）。
/// 原实现是拾取时给一张 TheGambit 牌；现按文本改为战斗开始直接施加原版 TheGambitPower（Debuff：受到未被格挡的攻击伤害即死），
/// 并用 AsyncLocal 开关 + ArtifactPower.TryModifyPowerAmountReceived 前缀，在本次施加中跳过人工制品的 Debuff 抵消（不消耗人工制品）。
/// </summary>
public sealed partial class RzdiyHex119Rune : RzdiyHexBatchRune
{
	private static readonly AsyncLocal<bool> BypassArtifactForGambit = new();

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		BypassArtifactForGambit.Value = true;
		try
		{
			TheGambitPower? applied = await PowerCmd.Apply<TheGambitPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature, null);
			PackLog.Info("Rzdiy119", $"TheGambitPower applied at combat start (artifact bypass, applied={applied != null}).");
		}
		finally
		{
			BypassArtifactForGambit.Value = false;
		}
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		int block = Owner.Creature.Block;
		if (block > 0)
		{
			await CreatureCmd.LoseBlock(choiceContext, Owner.Creature, block, null);
		}
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return;
		}

		await CreatureCmd.GainBlock(Owner.Creature, 40m, ValueProp.Unpowered, null);
	}

	// 只在 BeforeCombatStart 的 TheGambitPower 施加窗口内生效：让 ArtifactPower 的
	// TryModifyPowerAmountReceived 返回 false（不把本次 Debuff 的数值改成 0，也不登记为 modifier →
	// 后续 AfterModifyingPowerAmountReceived 不会 Decrement 人工制品）。其它时候原样走 Vanilla。
	[HarmonyPatch(typeof(ArtifactPower), nameof(ArtifactPower.TryModifyPowerAmountReceived))]
	private static class ArtifactBypassForGambitPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(PowerModel canonicalPower, decimal amount, ref decimal modifiedAmount)
		{
			if (!BypassArtifactForGambit.Value || canonicalPower is not TheGambitPower)
			{
				return true;
			}

			modifiedAmount = amount;
			return false;
		}
	}
}
