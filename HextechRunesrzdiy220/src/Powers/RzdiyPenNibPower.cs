using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>「尖端发明家」让钢笔尖提前触发时给予：你的下一张攻击牌造成双倍伤害。</summary>
/// <remarks>原版没有这样的能力，结构照原版的「巨大化」：攻击开始时锁定这次攻击，结束后减少 1 层。</remarks>
public sealed class RzdiyPenNibPower : PowerModel
{
	private sealed class Data
	{
		public AttackCommand? CommandToModify;
	}

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override object InitInternalData() => new Data();

	public override Task BeforeAttack(AttackCommand command)
	{
		if (command.ModelSource is CardModel { Type: CardType.Attack } card
			&& card.Owner.Creature == Owner
			&& command.DamageProps.IsPoweredAttack())
		{
			GetInternalData<Data>().CommandToModify ??= command;
		}

		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (cardSource == null || cardSource.Owner.Creature != Owner || !props.IsPoweredAttack())
		{
			return 1m;
		}

		if (GetInternalData<Data>().CommandToModify is { } command && cardSource != command.ModelSource)
		{
			return 1m;
		}

		// 钢笔尖自己也在这一击翻倍时不再叠乘。
		bool doubledByRelic = Owner.Player?.GetRelic<PenNib>() is { } penNib
			&& penNib.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay) > 1m;
		return doubledByRelic ? 1m : 2m;
	}

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		Data data = GetInternalData<Data>();
		if (command == data.CommandToModify)
		{
			data.CommandToModify = null;
			await PowerCmd.Decrement(this);
		}
	}
}
