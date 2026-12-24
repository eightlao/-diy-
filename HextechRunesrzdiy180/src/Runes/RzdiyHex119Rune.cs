namespace HextechRunesrzdiy180;

/// <summary>「孤注一掷」（通用）：战斗开始时获得孤注一掷，无视人工制品；回合开始时失去所有格挡，回合结束时获得 30 点格挡。</summary>
public sealed class RzdiyHex119Rune : PackHexRune
{
	private const decimal TurnEndBlock = 30m;

	private static readonly HextechScopedDepthGuard ApplyingGambit = new();

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await ApplyingGambit.RunAsync(() => PowerCmd.Apply<TheGambitPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature, null));
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner && !Owner.Creature.IsDead && Owner.Creature.Block > 0)
		{
			await CreatureCmd.LoseBlock(choiceContext, Owner.Creature, Owner.Creature.Block, null);
		}
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side == Owner.Creature.Side && !Owner.Creature.IsDead)
		{
			await CreatureCmd.GainBlock(Owner.Creature, TurnEndBlock, ValueProp.Unpowered, null);
		}
	}

	/// <summary>本海克斯给予孤注一掷时，人工制品不抵消，也不消耗层数。</summary>
	[HarmonyPatch(typeof(ArtifactPower), nameof(ArtifactPower.TryModifyPowerAmountReceived))]
	[PackPatch("rune.rzdiy-119.artifact-bypass", "孤注一掷", Hexes = [typeof(RzdiyHex119Rune)])]
	private static class ArtifactBypassPatch
	{
		[HarmonyPostfix]
		private static void Postfix(PowerModel canonicalPower, decimal amount, ref decimal modifiedAmount, ref bool __result)
		{
			if (ApplyingGambit.IsActive && canonicalPower is TheGambitPower)
			{
				modifiedAmount = amount;
				__result = false;
			}
		}
	}
}
