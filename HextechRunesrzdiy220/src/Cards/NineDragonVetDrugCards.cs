namespace HextechRunesrzdiy220;

/// <summary>「真·九龙之力」随机发放的九张牌：付出生命、最大生命值或属性，换取力量或生命。</summary>
/// <remarks>升级时正面数值 +2；正面效果是「翻倍」的两张牌改为负面代价 -1。</remarks>
public abstract class NineDragonVetDrugCardBase : HextechOwnerPoolTokenCard
{
	protected NineDragonVetDrugCardBase()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected Task LoseHpAsync(PlayerChoiceContext choiceContext, decimal amount, CardPlay cardPlay)
	{
		return CreatureCmd.Damage(choiceContext, Owner.Creature, amount, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
	}
}

public sealed class QunbolongCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => PackAssets.CardImages + "qunbolongCard.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(3m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await LoseHpAsync(choiceContext, 2m, cardPlay);
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars.Strength.BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Strength.UpgradeValueBy(2m);
	}
}

public sealed class QunbolongAcetateCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => PackAssets.CardImages + "qunbolongAcetateCard.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(3m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.LoseMaxHp(choiceContext, Owner.Creature, 1m, this);
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars.Strength.BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Strength.UpgradeValueBy(2m);
	}
}

public sealed class MetenoloneCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => PackAssets.CardImages + "metenoloneCard.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("TempStrength", 7m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, -2m, Owner.Creature, this);
		await PowerCmd.Apply<MetenoloneTemporaryStrengthPower>(choiceContext, Owner.Creature, DynamicVars["TempStrength"].BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["TempStrength"].UpgradeValueBy(2m);
	}
}

public sealed class StanozololCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => PackAssets.CardImages + "stanozololCard.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("HealAmount", 5m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.LoseMaxHp(choiceContext, Owner.Creature, 1m, this);
		await CreatureCmd.Heal(Owner.Creature, DynamicVars["HealAmount"].BaseValue);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["HealAmount"].UpgradeValueBy(2m);
	}
}

public sealed class TrestoloneCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => PackAssets.CardImages + "trestoloneCard.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(3m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<DexterityPower>(choiceContext, Owner.Creature, -2m, Owner.Creature, this);
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars.Strength.BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Strength.UpgradeValueBy(2m);
	}
}

public sealed class OralMetenoloneCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => PackAssets.CardImages + "oralMetenoloneCard.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(2m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<OralMetenoloneTemporaryStrengthPower>(choiceContext, Owner.Creature, 5m, Owner.Creature, this);
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars.Strength.BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Strength.UpgradeValueBy(2m);
	}
}

public sealed class OxandroloneCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => PackAssets.CardImages + "oxandroloneCard.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("SelfDamage", 3m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await LoseHpAsync(choiceContext, DynamicVars["SelfDamage"].BaseValue, cardPlay);

		int strength = Owner.Creature.GetPowerAmount<StrengthPower>();
		if (strength != 0)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, strength, Owner.Creature, this);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars["SelfDamage"].UpgradeValueBy(-1m);
	}
}

public sealed class OxymetholoneCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => PackAssets.CardImages + "oxymetholoneCard.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("TempStrength", 5m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await LoseHpAsync(choiceContext, 2m, cardPlay);
		await PowerCmd.Apply<OxymetholoneTemporaryStrengthPower>(choiceContext, Owner.Creature, DynamicVars["TempStrength"].BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["TempStrength"].UpgradeValueBy(2m);
	}
}

public sealed class WinstrolCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => PackAssets.CardImages + "winstrolCard.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("MaxHpLoss", 1m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		decimal maxHpLoss = DynamicVars["MaxHpLoss"].BaseValue;
		if (maxHpLoss > 0m)
		{
			await CreatureCmd.LoseMaxHp(choiceContext, Owner.Creature, maxHpLoss, this);
		}

		int strength = Owner.Creature.GetPowerAmount<StrengthPower>();
		if (strength > 0)
		{
			await PowerCmd.Apply<WinstrolTemporaryStrengthPower>(choiceContext, Owner.Creature, strength, Owner.Creature, this);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars["MaxHpLoss"].UpgradeValueBy(-1m);
	}
}
