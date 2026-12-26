using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>「升级：瓦皮」（通用）：瓦皮只吸收你未被格挡的伤害。拾起时获得一只 50 点生命的瓦皮，已持有时改为使其生命上限增加 50。</summary>
public sealed class RzdiyHex144Rune : PackHexRune
{
	private const int WuppyHp = 50;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		if (Owner.GetRelic<Wuppy>() is not { } owned)
		{
			Flash();
			Wuppy wuppy = (Wuppy)ModelDb.Relic<Wuppy>().ToMutable();
			wuppy.MaxHp = WuppyHp;
			await RelicCmd.Obtain(wuppy, Owner);
			return;
		}

		owned.MaxHp += WuppyHp;
		if (owned.CombatWuppy is { } pet)
		{
			pet.SetMaxHpInternal(pet.MaxHp + WuppyHp);
		}
	}

	public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount, ValueProp props, Creature? dealer)
	{
		return target == Owner.Creature
			&& !Owner.Creature.IsDead
			&& amount > 0m
			&& props.IsPoweredAttack()
			&& Owner.GetRelic<Wuppy>()?.CombatWuppy is { IsDead: false } pet
				? pet
				: target;
	}

	/// <summary>取消瓦皮在结算格挡之前替主人承受伤害的原有效果。</summary>
	[HarmonyPatch(typeof(WuppysLoyaltyPower), nameof(WuppysLoyaltyPower.ModifyPreBlockDamageTarget))]
	[PackPatch("rune.rzdiy-144.wuppy-unblocked-only", "升级：瓦皮", Hexes = [typeof(RzdiyHex144Rune)])]
	private static class WuppyUnblockedOnlyPatch
	{
		[HarmonyPostfix]
		private static void Postfix(WuppysLoyaltyPower __instance, Creature? target, ref Creature? __result)
		{
			if (__instance.Owner.PetOwner?.GetRelic<RzdiyHex144Rune>() != null)
			{
				__result = target;
			}
		}
	}

	/// <summary>战斗已结束时获得瓦皮（如弑神者延迟发奖）不要召唤宠物，只完成数值初始化。</summary>
	/// <remarks>
	/// 原版 Wuppy.AfterObtained 只判 `Owner.RunState.CurrentRoom is CombatRoom`；刚打赢（AfterCombatVictory）时房间还是战斗房，
	/// 但 CombatManager.IsInProgress 已经是 false → SummonPet → PlayerCmd.AddPet → CreatureCmd.Add 抛
	/// “Attempted to add a creature outside of combat”，把战斗胜利后的流程（发奖/存档）打断 → 卡死。
	/// 其它宠物遗物（Byrdpip/Byrdine/PaelsLegion）都先判 IsInProgress；这里与它们对齐：非战斗中只做原版的数值初始化，
	/// 宠物等下一次 BeforeCombatStart 再召。
	/// </remarks>
	[HarmonyPatch(typeof(Wuppy), nameof(Wuppy.AfterObtained))]
	[PackPatch("rune.rzdiy-144.wuppy-after-obtained-after-combat", "升级：瓦皮", Hexes = [typeof(RzdiyHex144Rune)])]
	private static class WuppyAfterObtainedAfterCombatPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(Wuppy __instance, ref Task __result)
		{
			if (CombatManager.Instance.IsInProgress)
			{
				return true;
			}

			if (__instance.MaxHp == 0)
			{
				__instance.MaxHp = 60;
			}
			__instance.CurrentHp = __instance.MaxHp;
			__result = Task.CompletedTask;
			return false;
		}
	}
}
