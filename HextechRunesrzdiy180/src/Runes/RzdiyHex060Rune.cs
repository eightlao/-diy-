using Godot;

namespace HextechRunesrzdiy180;

/// <summary>每当你激发一个充能球时，随机获得3点临时敏捷或3点临时力量</summary>
public sealed partial class RzdiyHex060Rune : RzdiyHexBatchRune
{
	private int _evokeOrdinal;

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);


	public override Task BeforeCombatStart()
	{
		_evokeOrdinal = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterOrbEvoked(PlayerChoiceContext choiceContext, OrbModel orb, IEnumerable<Creature> targets)
	{
		if (Owner.Creature.IsDead || orb.IsCanonical || orb.Owner != Owner)
		{
			return;
		}

		int ordinal = _evokeOrdinal++;
		RunState runState = (RunState)Owner.RunState;
		bool strength = HextechStableRandom.Index(
			runState,
			2,
			"rdiy-hex060",
			HextechStableRandom.PlayerKey(Owner),
			(Owner.Creature.CombatState?.RoundNumber ?? 0).ToString(),
			ordinal.ToString(),
			orb.Id.Entry) == 1;

		Flash();
		if (strength)
		{
			await PowerCmd.Apply<RzdiyHex060TemporaryStrengthPower>(choiceContext, Owner.Creature, 3m, Owner.Creature, null);
		}
		else
		{
			await PowerCmd.Apply<RzdiyHex060TemporaryDexterityPower>(choiceContext, Owner.Creature, 3m, Owner.Creature, null);
		}
	}

	// 自定义临时力量/敏捷 Power 没有独立图标资源：复用原版力量/敏捷图标，避免 UI 取到空贴图。
	[PackPatch("rzdiy-hex060.power-icon", "核心充能", Hexes = [typeof(RzdiyHex060Rune)])]
	[HarmonyPatch(typeof(PowerModel), "Icon", MethodType.Getter)]
	private static class RzdiyHex060PowerIconPatch
	{
		[HarmonyPostfix]
		private static void Postfix(PowerModel __instance, ref Texture2D __result)
		{
			if (__instance is RzdiyHex060TemporaryDexterityPower)
			{
				__result = ModelDb.Power<DexterityPower>().Icon;
			}
			else if (__instance is RzdiyHex060TemporaryStrengthPower)
			{
				__result = ModelDb.Power<StrengthPower>().Icon;
			}
		}
	}
}
