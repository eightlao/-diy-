using MegaCrit.Sts2.Core.Models.CardPools;

namespace HextechRunesrzdiy220;

/// <summary>「最佳队友」（储君，联机）：每场战斗的第一个回合开始时，对每名队友打出一张慷慨捐助+并将其消耗；每回合开始时，随机生成一张联机无色牌并打出。</summary>
public sealed class RzdiyHex005Rune : PackHexRune, IMultiplayerOnlyHex
{
	private bool _startedThisCombat;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Largesse>(upgrade: true)];

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		if (!_startedThisCombat)
		{
			_startedThisCombat = true;
			await PlayLargesseForTeammatesAsync(choiceContext);
		}

		if (Owner.Creature.IsAlive)
		{
			await PlayRandomMultiplayerColorlessAsync(choiceContext, combatState);
		}
	}

	private async Task PlayLargesseForTeammatesAsync(PlayerChoiceContext choiceContext)
	{
		List<Player> teammates = AutoPlay.GetOtherAlivePlayers(Owner);
		if (teammates.Count == 0)
		{
			return;
		}

		Flash(teammates.Select(static teammate => teammate.Creature));
		foreach (Player teammate in teammates)
		{
			await AutoPlay.PlayGeneratedAsync<Largesse>(Owner, choiceContext, teammate.Creature, upgraded: true, exhaust: true);
		}
	}

	private async Task PlayRandomMultiplayerColorlessAsync(PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		List<CardModel> pool = BuildStableCombatGenerationPool(ModelDb.CardPool<ColorlessCardPool>()
			.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
			.Where(static card => card.MultiplayerConstraint == CardMultiplayerConstraint.MultiplayerOnly));
		string turnKey = (Owner.PlayerCombatState?.TurnNumber ?? 0).ToString();
		if (PickStableGeneratedCard(combatState, pool, "rzdiy-005-colorless", turnKey) is not { } card)
		{
			return;
		}

		Creature? target = AutoPlay.PickTarget(Owner, card, "rzdiy-005-colorless-target", turnKey);
		Flash();
		await CardCmd.AutoPlay(choiceContext, card, target);
	}
}
