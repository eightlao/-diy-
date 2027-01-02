using MegaCrit.Sts2.Core.Models.Characters;
using static HextechRunes.HextechRarityTier;

namespace HextechRunesrzdiy220;

/// <summary>一条敌方海克斯登记：展示遗物、施加给每个敌人的能力，以及第一至第三幕的强度。</summary>
internal sealed record EnemyHexEntry(
	Type DisplayRelic,
	Type Power,
	HextechRarityTier Rarity,
	int AmountAct1,
	int AmountAct2,
	int AmountAct3,
	Func<IRunState, bool>? IsAvailable = null,
	EnemyHexFlags Flags = EnemyHexFlags.None);

internal static partial class PackCatalog
{
	// 展示遗物同时决定配置 ID，不能换；没有对应玩家海克斯的条目用专用的 *EnemyRune。
	private static readonly EnemyHexEntry[] EnemyHexes =
	[
		new(typeof(RareTreasureRune), typeof(RareTreasureEnemyPower), Prismatic, 2, 3, 3), // 稀世珍宝
		new(typeof(GoldRichesRune), typeof(GoldRichesEnemyPower), Gold, 25, 40, 60), // 金币灿灿
		new(typeof(BombardierRune), typeof(BombardierEnemyPower), Gold, 50, 25, 15), // 炸弹人
		new(typeof(RzdiyHex035Rune), typeof(RzdiyHex036EnemyPower), Gold, 1, 2, 3, CanReceiveBiasedCognition), // 偏差认知
		new(typeof(RzdiyHex041Rune), typeof(RzdiyHex042EnemyPower), Silver, 1, 1, 1), // 弱击
		new(typeof(RzdiyHex043Rune), typeof(RzdiyHex044EnemyPower), Prismatic, RzdiyHex044EnemyPower.ForgesDoubledAct1, RzdiyHex044EnemyPower.ForgesDoubledAct2, RzdiyHex044EnemyPower.ForgesDoubledAct3), // 超前消费
		// 层数减一才是每名友方追加的力量；登记 0 层不会施加能力，所以第一幕写 1。
		new(typeof(RzdiyHex047Rune), typeof(RzdiyHex048EnemyPower), Gold, 1, 2, 2, static run => run.Players.Count > 1), // 谁选的硫磺！
		new(typeof(RzdiyHex096Rune), typeof(RzdiyHex095EnemyPower), Gold, 4, 8, 12), // 安东尼的怨恨
		// 默认禁用（EnemyHexFlags.Disabled）：数值大且带「孤注一掷」处决，需玩家在配置里手动开启。
		new(typeof(RzdiyHex119Rune), typeof(RzdiyHex120EnemyPower), Gold, 25, 45, 120, Flags: EnemyHexFlags.Disabled), // 孤注一掷
		new(typeof(RzdiyHex110Rune), typeof(RzdiyHex121EnemyPower), Silver, 4, 8, 12), // 自动防御
		new(typeof(RzdiyHex124EnemyRune), typeof(RzdiyHex124EnemyPower), Prismatic, 1, 1, 2), // 祸不单行
		new(typeof(RzdiyHex125EnemyRune), typeof(RzdiyHex125EnemyPower), Prismatic, 1, 1, 1), // 痛苦永存
		new(typeof(RzdiyHex126EnemyRune), typeof(RzdiyHex126EnemyPower), Silver, 1, 1, 1), // 黑蜡烛
		new(typeof(RzdiyHex127Rune), typeof(RzdiyHex128EnemyPower), Gold, 50, 50, 50), // 撵轧
		new(typeof(RzdiyHex140Rune), typeof(RzdiyHex140EnemyPower), Prismatic, 1, 1, 1), // 强力护盾
		new(typeof(RzdiyHex145Rune), typeof(RzdiyHex146EnemyPower), Gold, 2, 2, 2), // 能量汲取
		// round185（0.1.0 · HextechRunesrzdiy220）：新增 10 个敌方海克斯。
		new(typeof(RzdiyHex165EnemyRune), typeof(RzdiyHex165EnemyPower), Prismatic, 1, 1, 1), // 蛇吞象（敌方）
		new(typeof(RzdiyHex166EnemyRune), typeof(RzdiyHex166EnemyPower), Prismatic, 1, 1, 1), // 图像损坏
		new(typeof(RzdiyHex167EnemyRune), typeof(RzdiyHex167EnemyPower), Gold, 1, 1, 1), // 符文圆顶
		new(typeof(RzdiyHex168EnemyRune), typeof(RzdiyHex168EnemyPower), Gold, 1, 1, 1), // 贪婪戒指
		new(typeof(RzdiyHex169EnemyRune), typeof(RzdiyHex169EnemyPower), Gold, 3, 2, 1), // 诅咒项链
		new(typeof(RzdiyHex170EnemyRune), typeof(RzdiyHex170EnemyPower), Silver, 5, 5, 5), // 小房子
		new(typeof(RzdiyHex171EnemyRune), typeof(RzdiyHex171EnemyPower), Gold, 1, 1, 1), // 次品淘汰
		new(typeof(RzdiyHex172EnemyRune), typeof(RzdiyHex172EnemyPower), Gold, 1, 1, 1), // 极速追杀
		new(typeof(RzdiyHex185EnemyRune), typeof(RzdiyHex185EnemyPower), Prismatic, 1, 1, 1), // 不安油灯
		new(typeof(RzdiyHex186EnemyRune), typeof(RzdiyHex186EnemyPower), Prismatic, 1, 1, 1) // 同生共死（敌方）
	];

	private static int RegisterEnemyHexes()
	{
		int failures = 0;
		foreach (EnemyHexEntry hex in EnemyHexes)
		{
			failures += TryRegister(hex.DisplayRelic, _ => HextechRunesApi.RegisterEnemyHex(
				hex.DisplayRelic,
				hex.Power,
				hex.Rarity,
				hex.AmountAct1,
				hex.AmountAct2,
				hex.AmountAct3,
				flags: hex.Flags,
				assetModId: ModInfo.Id,
				isAvailable: hex.IsAvailable));
		}

		return failures;
	}

	// 第一幕牌组太小；队伍里有故障机器人时偏差认知反而是收益，这两种情况不出现。
	private static bool CanReceiveBiasedCognition(IRunState run)
	{
		return run.CurrentActIndex > 0
			&& !run.Players.Any(static player => player.Character.Id == ModelDb.GetId<Defect>());
	}
}
