using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>掉落遗物时，有50%概率替换为黑星</summary>
public sealed partial class RzdiyHex057Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 战后/宝箱等房间奖励里出现的遗物奖励逐项做稳定 50% 判定；命中则整项替换为黑星。
	public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return false;
		}

		RunState runState = (RunState)Owner.RunState;
		bool changed = false;
		for (int i = 0; i < rewards.Count; i++)
		{
			if (rewards[i] is not RelicReward)
			{
				continue;
			}

			int roll = HextechStableRandom.IndexFromRawParts(
				100,
				runState.Rng.StringSeed,
				"rdiy-hex057",
				runState.CurrentActIndex.ToString(),
				runState.TotalFloor.ToString(),
				HextechStableRandom.PlayerKey(player),
				i.ToString());
			if (roll >= 50)
			{
				continue;
			}

			rewards[i] = new RelicReward(ModelDb.Relic<BlackStar>().ToMutable(), player);
			changed = true;
		}

		return changed;
	}
}
