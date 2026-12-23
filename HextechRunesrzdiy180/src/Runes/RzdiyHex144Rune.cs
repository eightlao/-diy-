using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>瓦皮只会吸收你未被格挡的伤害，获得一个50血的瓦皮，若已持有则使瓦皮生命上限+50</summary>
public sealed partial class RzdiyHex144Rune : RzdiyHexBatchRune
{
	private const int WuppyHp = 50;

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Wuppy? owned = Owner.GetRelic<Wuppy>();
		if (owned == null)
		{
			Flash();
			Wuppy wuppy = (Wuppy)ModelDb.Relic<Wuppy>().ToMutable();
			wuppy.MaxHp = WuppyHp;
			await RelicCmd.Obtain(wuppy, Owner);
			return;
		}

		// 已持有：只加生命上限；战斗中的瓦皮实体同步加上限。
		owned.MaxHp += WuppyHp;
		if (owned.CombatWuppy is { } pet )
		{
			pet.SetMaxHpInternal(pet.MaxHp + WuppyHp);
		}
	}

	public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount, ValueProp props, Creature? dealer)
	{
		if (target != Owner.Creature
			|| Owner.Creature.IsDead
			|| amount <= 0m
			|| !props.IsPoweredAttack())
		{
			return target;
		}

		Wuppy? wuppy = Owner.GetRelic<Wuppy>();
		if (wuppy?.CombatWuppy is not { } pet || pet.IsDead)
		{
			return target;
		}

		return pet;
	}

	// 原版 WuppysLoyaltyPower 在“格挡前”重定向全部攻击伤害；本海克斯改为只吸收格挡后剩余的未被格挡伤害。
	[HarmonyPatch(typeof(WuppysLoyaltyPower), nameof(WuppysLoyaltyPower.ModifyPreBlockDamageTarget))]
	[PackPatch("rune.rzdiy144.wuppy-unblocked-only", "升级：瓦皮", Hexes = [typeof(RzdiyHex144Rune)])]
	private static class WuppyUnblockedOnlyPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(WuppysLoyaltyPower __instance, Creature? target, ref Creature? __result)
		{
			if (__instance.Owner.PetOwner?.GetRelic<RzdiyHex144Rune>() == null)
			{
				return true;
			}

			__result = target;
			return false;
		}
	}
}
