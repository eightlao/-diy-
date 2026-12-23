using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>「实验体」（通用）：每经过 5 个房间获得一个蜥蜴尾巴；你触发蜥蜴尾巴时，获得 3 点力量，最大生命提升 25%。</summary>
public sealed class ExperimentSubjectRune : PackHexRune
{
	private int _roomsEntered;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedRoomsEntered
	{
		get => _roomsEntered;
		set
		{
			_roomsEntered = Math.Max(0, value);
			InvokeDisplayAmountChanged();
		}
	}

	public override bool ShowCounter => true;

	public override int DisplayAmount => IsCanonical ? 0 : _roomsEntered;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("RoomsPerTail", 5m),
		new PowerVar<StrengthPower>(3m),
		new DynamicVar("MaxHpPercent", 25m)
	];

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		SavedRoomsEntered++;
		if (_roomsEntered >= DynamicVars["RoomsPerTail"].IntValue)
		{
			SavedRoomsEntered = 0;
			Flash();
			await RelicBundleGrantHelper.GrantRelics(Owner, [typeof(LizardTail)]);
		}
	}

	private async Task OnLizardTailTriggered()
	{
		Creature creature = Owner.Creature;
		if (creature.IsDead)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<StrengthPower>(creature, DynamicVars.Strength.BaseValue, creature, null);
		if (!creature.IsDead)
		{
			decimal maxHpGain = Math.Max(1m, Math.Floor(creature.MaxHp * DynamicVars["MaxHpPercent"].BaseValue / 100m));
			await CreatureCmd.GainMaxHp(creature, maxHpGain);
		}
	}

	/// <summary>蜥蜴尾巴救回持有者之后触发。</summary>
	/// <remarks>原版只通知阻止死亡的那个模型自己，其他模型没有对应的 Hook。</remarks>
	[HarmonyPatch(typeof(LizardTail), nameof(LizardTail.AfterPreventingDeath))]
	[PackPatch("rune.experiment-subject.lizard-tail", "实验体", Hexes = [typeof(ExperimentSubjectRune)])]
	private static class LizardTailPatch
	{
		[HarmonyPostfix]
		private static void Postfix(LizardTail __instance, Creature creature, ref Task __result)
		{
			if (creature == __instance.Owner.Creature && __instance.Owner.GetRelic<ExperimentSubjectRune>() is { } rune)
			{
				__result = TriggerAfterRevive(__result, rune);
			}
		}

		private static async Task TriggerAfterRevive(Task original, ExperimentSubjectRune rune)
		{
			await original;
			await rune.OnLizardTailTriggered();
		}
	}
}
