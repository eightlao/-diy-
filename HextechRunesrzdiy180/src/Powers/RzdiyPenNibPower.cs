using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>
/// 094 尖端发明家跨过钢笔尖阈值时授予的“下一张攻击牌双倍伤害”buff（原版无 PenNib buff，照 GigantificationPower 的 next-attack 结构写）。
/// 图标由 PackPowerIconHooks 重定向为原版 PenNib 遗物图标；PowerModel.Id = RZDIY_PEN_NIB_POWER。
/// </summary>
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
		if (command.ModelSource is not CardModel cardModel)
		{
			return Task.CompletedTask;
		}
		if (cardModel.Owner.Creature != Owner)
		{
			return Task.CompletedTask;
		}
		if (cardModel.Type != CardType.Attack)
		{
			return Task.CompletedTask;
		}
		if (!command.DamageProps.IsPoweredAttack())
		{
			return Task.CompletedTask;
		}

		Data data = GetInternalData<Data>();
		if (data.CommandToModify != null)
		{
			return Task.CompletedTask;
		}
		data.CommandToModify = command;
		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (cardSource == null || cardSource.Owner.Creature != Owner || !props.IsPoweredAttack())
		{
			return 1m;
		}

		Data data = GetInternalData<Data>();
		if (data.CommandToModify == null || cardSource == data.CommandToModify.ModelSource)
		{
			// 原版 PenNib 的 AttackToDouble 若会在同一击也 ×2，则本 buff 只当“替代”不叠乘（避免 ×4）。
			PenNib? penNib = Owner.Player?.GetRelic<PenNib>();
			if (penNib != null && penNib.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay) > 1m)
			{
				return 1m;
			}
			return 2m;
		}
		return 1m;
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
