using MegaCrit.Sts2.Core.Models.CardPools;

namespace HextechRunesrzdiy180;

/// <summary>战斗开始时，对所有队友打出一张慷慨捐助+，并将其消耗，回合开始时，随机生成一张联机无色牌并打出。</summary>
public sealed partial class RzdiyHex005Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Largesse>(upgrade: true)
	];
	private bool _startedThisCombat;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsRegentPlayer(player);

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		if (!_startedThisCombat)
		{
			_startedThisCombat = true;
			List<Player> teammates = RzdiyHexBatch001_023_Helper.OtherAlivePlayers(Owner);
			if (teammates.Count > 0)
			{
				Flash(teammates.Select(static teammate => teammate.Creature));
				foreach (Player teammate in teammates)
				{
					try
					{
						await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<Largesse>(
							Owner,
							choiceContext,
							teammate.Creature,
							upgraded: true,
							exhaustAfterPlay: true);
					}
					catch (Exception ex)
					{
						PackLog.Warn("RzdiyHex005", $"Largesse auto-play failed: source={Owner.NetId} target={teammate.NetId} error={ex.GetType().Name}: {ex.Message}");
					}
				}
			}
		}

		await PlayRandomMultiplayerColorlessAsync(choiceContext, combatState);
	}

	private async Task PlayRandomMultiplayerColorlessAsync(PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		// 「联机无色牌」= 无色牌池里只能联机使用的那些牌（MultiplayerConstraint = MultiplayerOnly）。
		IEnumerable<CardModel> candidates = ModelDb.CardPool<ColorlessCardPool>()
			.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
			.Where(static card => card.MultiplayerConstraint == CardMultiplayerConstraint.MultiplayerOnly);
		List<CardModel> pool = BuildStableCombatGenerationPool(candidates);
		if (pool.Count == 0)
		{
			return;
		}

		string turnKey = (Owner.PlayerCombatState?.TurnNumber ?? 0).ToString();
		CardModel? card = PickStableGeneratedCard(combatState, pool, "rzdiy-005-colorless", turnKey);
		if (card == null)
		{
			return;
		}

		Creature? target = RzdiyHexBatch001_023_Helper.PickAutoPlayTarget(Owner, card, "rzdiy-005-colorless-target", turnKey);
		Flash();
		await CardCmd.AutoPlay(choiceContext, card, target);
	}
}
