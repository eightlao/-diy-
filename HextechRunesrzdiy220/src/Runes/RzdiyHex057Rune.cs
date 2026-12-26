using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>「恶性畸变」（通用）：奖励里的每个遗物都有 50% 概率替换为黑星。</summary>
public sealed class RzdiyHex057Rune : PackHexRune
{
	private const int ReplaceChancePercent = 50;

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
			if (roll < ReplaceChancePercent)
			{
				rewards[i] = new RelicReward(ModelDb.Relic<BlackStar>().ToMutable(), player);
				changed = true;
			}
		}

		return changed;
	}
}
