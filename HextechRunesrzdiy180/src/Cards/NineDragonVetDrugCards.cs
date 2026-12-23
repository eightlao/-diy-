using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

/// <summary>
/// 真.九龙之力 · 九种兽药（0 费、消耗的 Token 技能牌；卡图复用模组既有龙魂卡面）。
///
/// 升级数据（用户规则）：升级后所有“正面数值”+2；若正面是“翻倍”类效果（氧雄龙的力量翻倍、
/// 康力龙获得等同于当前力量的临时力量），则把负面代价减 1。
/// 正面用 DynamicVars/占位符驱动，升级后用 {X:diff()} 自动显示新数值。
/// </summary>
public abstract class NineDragonVetDrugCardBase : HextechOwnerPoolTokenCard
{
	protected NineDragonVetDrugCardBase()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
}

public sealed class QunbolongCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => HextechAssets.QunbolongCardPortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(3m)];

	public QunbolongCard() : base()
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.Damage(choiceContext, Owner.Creature, 2m, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars.Strength.BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Strength.UpgradeValueBy(2m);
	}
}

public sealed class QunbolongAcetateCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => HextechAssets.QunbolongAcetateCardPortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(3m)];

	public QunbolongAcetateCard() : base()
	{
	}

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
	public override string PortraitPath => HextechAssets.MetenoloneCardPortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("TempStrength", 7m)];

	public MetenoloneCard() : base()
	{
	}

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
	public override string PortraitPath => HextechAssets.StanozololCardPortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("HealAmount", 5m)];

	public StanozololCard() : base()
	{
	}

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
	public override string PortraitPath => HextechAssets.TrestoloneCardPortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(3m)];

	public TrestoloneCard() : base()
	{
	}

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
	public override string PortraitPath => HextechAssets.OralMetenoloneCardPortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(2m)];

	public OralMetenoloneCard() : base()
	{
	}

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
	public override string PortraitPath => HextechAssets.OxandroloneCardPortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("SelfDamage", 3m)];

	public OxandroloneCard() : base()
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.Damage(choiceContext, Owner.Creature, DynamicVars["SelfDamage"].BaseValue, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
		int strength = Owner.Creature.GetPowerAmount<StrengthPower>();
		if (strength != 0)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, strength, Owner.Creature, this);
		}
	}

	protected override void OnUpgrade()
	{
		// 翻倍正面：负面代价 3→2。
		DynamicVars["SelfDamage"].UpgradeValueBy(-1m);
	}
}

public sealed class OxymetholoneCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => HextechAssets.OxymetholoneCardPortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("TempStrength", 5m)];

	public OxymetholoneCard() : base()
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.Damage(choiceContext, Owner.Creature, 2m, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
		await PowerCmd.Apply<OxymetholoneTemporaryStrengthPower>(choiceContext, Owner.Creature, DynamicVars["TempStrength"].BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["TempStrength"].UpgradeValueBy(2m);
	}
}

public sealed class WinstrolCard : NineDragonVetDrugCardBase
{
	public override string PortraitPath => HextechAssets.WinstrolCardPortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("MaxHpLoss", 1m)];

	public WinstrolCard() : base()
	{
	}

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
		// 翻倍正面：负面代价 1→0（升级后不再失去生命上限）。
		DynamicVars["MaxHpLoss"].UpgradeValueBy(-1m);
	}
}
