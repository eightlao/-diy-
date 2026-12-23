namespace HextechRunesrzdiy180;

// ============================================================================
// 128 撵轧（敌方，金色）
// 新效果（2026-12-21）：所有敌人真正获得 50 层原版「残酷」（CrueltyPower）：拥有者攻击易伤目标时，
// 在易伤倍率上额外 +Amount%（数值 50 → +50%）。原版 VulnerablePower.ModifyDamageMultiplicative 会取
// dealer.GetPower<CrueltyPower>()，所以敌人持有它即可按原版规则生效，无需自写敌方版。
// RzdiyHex128EnemyPower 仍是登记用的占位 Power；AfterApplied 时给所有存活敌人（含战中新出现的敌人）补上
// 原版 CrueltyPower 50 层。旧的 RzdiyHex128CrueltyPatch 仅保留为“敌人已有占位但尚无 CrueltyPower”的兜底，
// 一旦 CrueltyPower 已存在立即 return，避免双倍 +50%。
// ============================================================================

public sealed class RzdiyHex128EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		if (Owner.CombatState is not { } combatState)
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		PlayerChoiceContext choiceContext = new ThrowingPlayerChoiceContext();
		foreach (Creature enemy in enemies)
		{
			if (enemy.GetPower<CrueltyPower>() == null)
			{
				await PowerCmd.Apply<CrueltyPower>(choiceContext, enemy, Amount, Owner, null);
			}
		}
	}
}

[HarmonyPatch(typeof(VulnerablePower), nameof(VulnerablePower.ModifyDamageMultiplicative))]
internal static class RzdiyHex128CrueltyPatch
{
	[HarmonyPostfix]
	private static void Postfix(VulnerablePower __instance, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay, ref decimal __result)
	{
		if (dealer == null
			|| target == null
			|| __instance.Owner != target
			|| !props.IsPoweredAttack())
		{
			return;
		}

		// 新效果已在 AfterApplied 给敌人挂上原版 CrueltyPower（会走原版倍率）；一旦已有它就不重复加。
		if (dealer.GetPower<CrueltyPower>() != null)
		{
			return;
		}

		RzdiyHex128EnemyPower? cruelty = dealer.GetPower<RzdiyHex128EnemyPower>();
		if (cruelty == null || cruelty.Amount <= 0)
		{
			return;
		}

		// 兼容旧存档/极少数 AfterApplied 未跑到的路径：保持原兜底 +Amount%。
		__result += (decimal)cruelty.Amount / 100m;
	}
}
