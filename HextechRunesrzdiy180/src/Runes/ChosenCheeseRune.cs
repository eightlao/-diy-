using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>「芝士！」（通用）：拾起时获得一个天选芝士；之后每获得 3 个遗物，再获得一个天选芝士。</summary>
public sealed class ChosenCheeseRune : PackHexRune
{
	private int _relicsGainedSinceCheese;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedRelicsGainedSinceCheese
	{
		get => _relicsGainedSinceCheese;
		set
		{
			_relicsGainedSinceCheese = Math.Max(0, value);
			InvokeDisplayAmountChanged();
		}
	}

	public override bool HasUponPickupEffect => true;

	public override bool ShowCounter => true;

	public override int DisplayAmount => IsCanonical ? 0 : _relicsGainedSinceCheese;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("RelicsPerCheese", 3m),
		new MaxHpVar(1m)
	];

	public override async Task AfterObtained()
	{
		await GrantCheese();
	}

	private async Task CountRelic()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		SavedRelicsGainedSinceCheese++;
		if (_relicsGainedSinceCheese >= DynamicVars["RelicsPerCheese"].IntValue)
		{
			SavedRelicsGainedSinceCheese = 0;
			await GrantCheese();
		}
	}

	private async Task GrantCheese()
	{
		Flash();
		await RelicBundleGrantHelper.GrantRelics(Owner, [typeof(ChosenCheese)]);
	}

	/// <summary>获得遗物的流程结束后计数，本效果给的天选芝士也计入，只有本海克斯自己不计。</summary>
	/// <remarks>原版没有“获得遗物后”的 Hook：AfterRewardTaken 只覆盖奖励界面，商店和事件直接发放的遗物都不经过它。</remarks>
	[HarmonyPatch(typeof(RelicCmd), nameof(RelicCmd.Obtain), typeof(RelicModel), typeof(Player), typeof(int))]
	[PackPatch("rune.chosen-cheese.relic-obtain", "芝士！", Hexes = [typeof(ChosenCheeseRune)])]
	private static class RelicObtainPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RelicModel relic, Player player, ref Task<RelicModel> __result)
		{
			if (relic is not ChosenCheeseRune && player.GetRelic<ChosenCheeseRune>() is { } rune)
			{
				__result = CountAfterObtain(__result, rune);
			}
		}

		private static async Task<RelicModel> CountAfterObtain(Task<RelicModel> original, ChosenCheeseRune rune)
		{
			RelicModel obtained = await original;
			await rune.CountRelic();
			return obtained;
		}
	}
}
