using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

/// <summary>「极速追杀」（通用，黄金）：每幕地图多两层精英；进入精英战时回复 25% 最大生命。</summary>
public sealed class RapidHuntRune : PackHexRune
{
	private const decimal EliteHealPercent = 25m;

	public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)
	{
		return MapAugmentation.Apply(runState, map);
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		if (room is not CombatRoom { RoomType: RoomType.Elite } || Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		decimal heal = Math.Max(1m, Math.Floor(Owner.Creature.MaxHp * EliteHealPercent / 100m));
		Flash([Owner.Creature]);
		return CreatureCmd.Heal(Owner.Creature, heal);
	}
}
