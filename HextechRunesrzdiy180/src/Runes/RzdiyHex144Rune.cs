using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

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
}
