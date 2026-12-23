using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>
/// 实验体（通用，棱彩）：每经过五个房间获得一个蜥蜴尾巴；每当你触发蜥蜴尾巴时，力量 +3、最大生命值提升 25%。
/// 2026-12-22 round128：RoomsPerTail 4→5（H/块/11语同步）。
/// 蜥蜴尾巴的触发只回调 preventer 自身（Hook.AfterPreventingDeath 只调 preventer），所以用 Postfix 包住
/// LizardTail.AfterPreventingDeath 的返回任务来识别“这次确实是蜥蜴尾巴救了命”。
/// </summary>
public sealed class ExperimentSubjectRune : HextechRelicBase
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
		if (_roomsEntered < DynamicVars["RoomsPerTail"].IntValue)
		{
			return;
		}

		SavedRoomsEntered = 0;
		Flash();
		await RelicBundleGrantHelper.GrantRelics(Owner, [typeof(LizardTail)]);
	}

	internal async Task OnLizardTailTriggered(Player player)
	{
		if (player != Owner || player.Creature.IsDead)
		{
			return;
		}

		Flash([player.Creature]);
		await PowerCmd.Apply<StrengthPower>(player.Creature, DynamicVars.Strength.BaseValue, player.Creature, null);
		decimal maxHpGain = Math.Max(1m, Math.Floor((decimal)player.Creature.MaxHp * DynamicVars["MaxHpPercent"].BaseValue / 100m));
		await CreatureCmd.GainMaxHp(player.Creature, maxHpGain);
	}

	[HarmonyPatch(typeof(LizardTail), nameof(LizardTail.AfterPreventingDeath))]
	[PackPatch("rune.experiment-subject.lizard-tail", "实验体", Hexes = [typeof(ExperimentSubjectRune)])]
	private static class LizardTailPatch
	{
		[HarmonyPostfix]
		private static void Postfix(LizardTail __instance, Creature creature, ref Task __result)
		{
			Player? owner = __instance.Owner;
			if (owner == null || creature != owner.Creature)
			{
				return;
			}

			if (owner.GetRelic<ExperimentSubjectRune>() is not { } rune)
			{
				return;
			}

			__result = AfterLizardTailAsync(__result, rune, owner);
		}

		private static async Task AfterLizardTailAsync(Task original, ExperimentSubjectRune rune, Player owner)
		{
			await original;
			await rune.OnLizardTailTriggered(owner);
		}
	}
}
