namespace HextechRunesrzdiy180;

// ============================================================================
// 第 1 组（RzdiyHex001–023）的 1:1 补充模型。
// 新增类型清单（需要 lead 统一注册/本地化）：
//   - RzdiyConsumeCard           (001 耗尽 / STS1 Consume)
//   - RzdiyDamaruRelic           (009 手摇鼓 / STS1 Damaru，继承 HextechRelicBase；需加入 SharedRelicPool)
//   - RzdiyMantraPower           (009 真言计数；满 10 层进神格)
//   - RzdiyDivinityPower         (009 神格：本回合攻击三倍伤害)
//   - RzdiyNecronomicurseCard    (018 死灵诅咒 / STS1 Necronomicurse)
//   - RzdiyLessonLearnedCard     (023 勤学精进 / STS1 Lesson Learned)
// ============================================================================

/// <summary>
/// 001「耗尽」：STS1 故障机器人 Consume 的 1:1 移植（按本海克斯描述「耗尽能耗减一」：费用 2 → 1）。
/// 1 费技能：获得 2 点集中；失去 1 个充能球栏位（升级后获得 3 点集中）。
/// </summary>
public sealed class RzdiyConsumeCard : HextechOwnerPoolTokenCard
{
	private const string ConsumePortraitPath = "res://HextechRunesrzdiy180/images/cards/sts1_consume_art.png";

	public override string PortraitPath => ConsumePortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<FocusPower>(2m),
		new DynamicVar("OrbSlots", 1m)
	];

	public RzdiyConsumeCard()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
		await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, DynamicVars["FocusPower"].BaseValue, Owner.Creature, this);
		OrbCmd.RemoveSlots(Owner, DynamicVars["OrbSlots"].IntValue);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["FocusPower"].UpgradeValueBy(1m);
	}
}
