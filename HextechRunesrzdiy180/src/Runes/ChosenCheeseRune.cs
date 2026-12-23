using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>芝士!（通用，黄金）：获得一个天选芝士；此后每获得 3 个遗物，再获得一个天选芝士（含本效果得到的天选芝士）。</summary>
public sealed class ChosenCheeseRune : HextechRelicBase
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

	public override bool ShowCounter => true;

	public override int DisplayAmount => IsCanonical ? 0 : _relicsGainedSinceCheese;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("RelicsPerCheese", 3m),
		new MaxHpVar(1m)
	];


	public override async Task AfterObtained()
	{
		Flash();
		await RelicBundleGrantHelper.GrantRelics(Owner, [typeof(ChosenCheese)]);
	}

	private async Task OnRelicObtainedAsync(Player player)
	{
		if (player != Owner || player.Creature.IsDead)
		{
			return;
		}

		SavedRelicsGainedSinceCheese++;
		int threshold = DynamicVars["RelicsPerCheese"].IntValue;
		if (threshold <= 0 || _relicsGainedSinceCheese < threshold)
		{
			return;
		}

		SavedRelicsGainedSinceCheese = 0;
		Flash();
		await RelicBundleGrantHelper.GrantRelics(Owner, [typeof(ChosenCheese)]);
	}

	// 原版获得遗物没有可挂的模型 Hook（AfterRewardTaken 只覆盖战后奖励屏的 RelicReward，商店/事件直发都漏）。
	// 这里包住 RelicCmd.Obtain 的返回任务，在原版获得流程结束后计数；海克斯符文自身不计数，
	// 但通过本效果得到的天选芝士（ChosenCheese）计 1 个遗物（用户 2026-12-19 要求）。
	[HarmonyPatch(typeof(RelicCmd), nameof(RelicCmd.Obtain), typeof(RelicModel), typeof(Player), typeof(int))]
	[PackPatch("rune.chosen-cheese.relic-obtain", "芝士!", Hexes = [typeof(ChosenCheeseRune)])]
	private static class RelicObtainPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RelicModel relic, Player player, ref Task<RelicModel> __result)
		{
			if (relic is ChosenCheeseRune)
			{
				return;
			}

			if (player.GetRelic<ChosenCheeseRune>() is not { } rune)
			{
				return;
			}

			__result = CountAfterAsync(__result, rune, player);
		}

		private static async Task<RelicModel> CountAfterAsync(Task<RelicModel> original, ChosenCheeseRune rune, Player player)
		{
			RelicModel result = await original;
			await rune.OnRelicObtainedAsync(player);
			return result;
		}
	}
}
