using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;

namespace HextechRunes;

/// <summary>极速追杀（通用，黄金）：本层地图额外增加两层全是精英的节点；进入精英节点时回复 25% 最大生命。</summary>
public sealed class RapidHuntRune : HextechRelicBase
{
	private const decimal EliteHealPercent = 25m;

	public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)
	{
		return HextechMapAugmentation.Apply(runState, map, actIndex);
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
