using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;

namespace HextechRunesrzdiy220;

/// <summary>敌方「蛇吞象」：每场战斗敌方首次造成伤害时，给予该玩家其最大生命 5% 的中毒。</summary>
public sealed class RzdiyHex165EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "serpentsFangRune.png";
}

public sealed class RzdiyHex165EnemyPower : EnemyHexPower
{
	private static readonly ConditionalWeakTable<ICombatState, StrongBox<bool>> Used = new();

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (dealer is not { Side: CombatSide.Enemy } || target.Side != CombatSide.Player || result.TotalDamage <= 0 || Owner.CombatState is not { } combatState)
		{
			return;
		}

		StrongBox<bool> flag = Used.GetValue(combatState, static _ => new StrongBox<bool>(false));
		if (flag.Value)
		{
			return;
		}

		flag.Value = true;
		int poison = Math.Max(1, (int)Math.Floor(target.MaxHp * 5m / 100m));
		await PowerCmd.Apply<PoisonPower>(choiceContext, target, poison, dealer, null);
	}
}

/// <summary>敌方「图像损坏」：卡牌名称、描述与卡面变为乱码。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex166EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "corruptedBranchRune.png";
}

public sealed class RzdiyHex166EnemyPower : EnemyHexPower;

/// <summary>敌方「符文圆顶」：敌人意图不可见。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex167EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "whiteHoleRune.png";
}

public sealed class RzdiyHex167EnemyPower : EnemyHexPower;

/// <summary>敌方「贪婪戒指」：玩家不能跳过卡牌选项。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex168EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "makeItMineRune.png";
}

public sealed class RzdiyHex168EnemyPower : EnemyHexPower
{
	[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyCardRewardAlternatives))]
	[PackPatch("enemy-hex.rzdiy-168.no-skip-reward", "敌方海克斯：贪婪戒指")]
	private static class NoSkipRewardPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player player, List<CardRewardAlternative> alternatives)
		{
			if (player?.RunState is not { } runState || !EnemyHexState.IsActive<RzdiyHex168EnemyRune>(runState))
			{
				return;
			}

			alternatives.RemoveAll(static alternative => string.Equals(alternative.OptionId, "Skip", StringComparison.OrdinalIgnoreCase));
		}
	}
}

/// <summary>敌方「诅咒项链」：前方 5/4/3 层以外的房间类型不可见。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex169EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "vakuuMockeryRune.png";
}

public sealed class RzdiyHex169EnemyPower : EnemyHexPower
{
	/// <summary>前方 5/4/3 层以外的房间类型一律显示为未知房间。只影响本机画面。</summary>
	[HarmonyPatch(typeof(NNormalMapPoint), "UpdateIcon")]
	[PackPatch("enemy-hex.rzdiy-169.room-type-icon", "敌方海克斯：诅咒项链")]
	private static class RoomTypeIconPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NNormalMapPoint __instance)
		{
			if (RunManager.Instance?.DebugOnlyGetState() is not { } runState
				|| !EnemyHexState.IsActive<RzdiyHex169EnemyRune>(runState))
			{
				return;
			}

			int limit = runState.CurrentActIndex switch { 0 => 5, 1 => 4, _ => 3 };
			int currentRow = runState.CurrentMapCoord?.row ?? 0;
			if (__instance.Point.coord.row - currentRow <= limit)
			{
				return;
			}

			if (VanillaMembers.MapPointIcon?.GetValue(__instance) is TextureRect icon)
			{
				icon.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.IconPath("map_unknown"));
			}

			if (VanillaMembers.MapPointOutline?.GetValue(__instance) is TextureRect outline)
			{
				outline.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.OutlinePath("map_unknown"));
			}
		}
	}
}

/// <summary>敌方「小房子」：敌人获得 5 点基础生命上限，战斗开始时获得 5 点格挡和 1 点力量（按玩家人数提升）。</summary>
public sealed class RzdiyHex170EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "homeguardRune.png";
}

public sealed class RzdiyHex170EnemyPower : EnemyHexPower
{
	private static readonly ConditionalWeakTable<Creature, StrongBox<bool>> Applied = new();

	public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		if (!Owner.IsAlive)
		{
			return;
		}

		StrongBox<bool> flag = Applied.GetValue(Owner, static _ => new StrongBox<bool>(false));
		if (flag.Value)
		{
			return;
		}

		flag.Value = true;
		int players = Math.Max(1, Owner.CombatState?.Players.Count ?? 1);
		await CreatureCmd.SetMaxHp(Owner, Owner.MaxHp + 5 * players);
		await CreatureCmd.GainBlock(Owner, 5 * players, ValueProp.Unpowered, null);
		await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner, 1m, Owner, null);
	}
}

/// <summary>敌方「次品淘汰」：玩家打出未升级的牌时，将其消耗。</summary>
public sealed class RzdiyHex171EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "shrinkEngineRune.png";
}

public sealed class RzdiyHex171EnemyPower : EnemyHexPower
{
	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		CardModel card = cardPlay.Card;
		if (CombatManager.Instance.IsOverOrEnding
			|| card.IsUpgraded
			|| card.Type is CardType.Status or CardType.Curse
			|| cardPlay.ResultPile == PileType.Exhaust
			|| card.Keywords.Contains(CardKeyword.Exhaust))
		{
			return;
		}

		await CardCmd.Exhaust(choiceContext, card, causedByEthereal: false, skipVisuals: true);
	}
}

/// <summary>敌方「极速追杀」：每幕地图额外增加一层全是精英的节点。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex172EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "keystoneHunterRune.png";
}

public sealed class RzdiyHex172EnemyPower : EnemyHexPower;

/// <summary>敌方「不安油灯」：敌人给予的负面效果翻倍。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex185EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "mysteryRune.png";
}

public sealed class RzdiyHex185EnemyPower : EnemyHexPower
{
	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (amount <= 0m
			|| target.Side != CombatSide.Player
			|| applier is not { Side: CombatSide.Enemy }
			|| canonicalPower.Type != PowerType.Debuff
			|| target.CombatState is not { } combatState
			|| combatState.Enemies.FirstOrDefault(static enemy => enemy.IsAlive) != Owner)
		{
			return false;
		}

		modifiedAmount = amount * 2m;
		return true;
	}
}

/// <summary>敌方「同生共死」：所有敌人获得生命链接。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex186EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "doubleExistenceRune.png";
}

public sealed class RzdiyHex186EnemyPower : EnemyHexPower
{
	[ThreadStatic] private static bool _sharing;

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (_sharing
			|| target.Side != CombatSide.Enemy
			|| result.UnblockedDamage <= 0
			|| target.CombatState is not { } combatState
			|| combatState.Enemies.FirstOrDefault(static enemy => enemy.IsAlive) != Owner)
		{
			return;
		}

		List<Creature> others = combatState.Enemies.Where(enemy => enemy != target && enemy.IsAlive).ToList();
		if (others.Count == 0)
		{
			return;
		}

		_sharing = true;
		try
		{
			foreach (Creature other in others)
			{
				await CreatureCmd.Damage(choiceContext, other, result.UnblockedDamage, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, null, null);
			}
		}
		finally
		{
			_sharing = false;
		}
	}
}

/// <summary>敌方「图像损坏」：卡牌名称、效果描述与卡面全部变成毫无可读性的乱码。</summary>
internal static class RzdiyHex166ImageCorruption
{
	private const string Glyphs = "!@#$%^&*()-_=+;:',.<>?/~abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

	private static readonly Dictionary<string, Texture2D> NoiseCache = new();

	private static bool IsActive(CardModel card)
	{
		// 选卡界面/图鉴等处的卡牌可能还没有 Owner：回退到当前这一局的 RunState，仍按 166 是否生效判定。
		if (card.Owner?.RunState is { } runState)
		{
			return EnemyHexState.IsActive<RzdiyHex166EnemyRune>(runState);
		}

		return RunManager.Instance.DebugOnlyGetState() is RunState currentRun && EnemyHexState.IsActive<RzdiyHex166EnemyRune>(currentRun);
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.Title), MethodType.Getter)]
	[PackPatch("enemy-hex.rzdiy-166.title-scramble", "敌方海克斯：图像损坏")]
	private static class TitleScramblePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			if (IsActive(__instance) && !string.IsNullOrEmpty(__result))
			{
				__result = Gibberish(__instance.Id.Entry + "#title", 4, 10);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetDescriptionForPile), typeof(PileType), typeof(Creature))]
	[PackPatch("enemy-hex.rzdiy-166.description-scramble", "敌方海克斯：图像损坏")]
	private static class DescriptionScramblePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			if (IsActive(__instance) && !string.IsNullOrEmpty(__result))
			{
				__result = Gibberish(__instance.Id.Entry + "#desc", 24, 64);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetDescriptionForUpgradePreview))]
	[PackPatch("enemy-hex.rzdiy-166.description-upgrade-preview", "敌方海克斯：图像损坏")]
	private static class UpgradePreviewScramblePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			if (IsActive(__instance) && !string.IsNullOrEmpty(__result))
			{
				__result = Gibberish(__instance.Id.Entry + "#desc-upgrade", 24, 64);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.Portrait), MethodType.Getter)]
	[PackPatch("enemy-hex.rzdiy-166.portrait-noise", "敌方海克斯：图像损坏")]
	private static class PortraitNoisePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref Texture2D __result)
		{
			if (IsActive(__instance))
			{
				__result = NoiseTexture(__instance.Id.Entry + "#portrait", 96, 96);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.BigPortrait), MethodType.Getter)]
	[PackPatch("enemy-hex.rzdiy-166.big-portrait-noise", "敌方海克斯：图像损坏")]
	private static class BigPortraitNoisePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref Texture2D __result)
		{
			if (IsActive(__instance))
			{
				__result = NoiseTexture(__instance.Id.Entry + "#big-portrait", 256, 256);
			}
		}
	}

	// 完全重新生成的乱码：字符集与原文字无关，不用原字打乱，不保留任何可读片段。
	private static string Gibberish(string key, int minLength, int maxLength)
	{
		var rng = new Random(Seed(key));
		int length = rng.Next(minLength, maxLength + 1);
		char[] chars = new char[length];
		for (int i = 0; i < length; i++)
		{
			chars[i] = Glyphs[rng.Next(Glyphs.Length)];
		}

		return new string(chars);
	}

	// 卡面：程序化随机色块噪声纹理，完全不可识别。
	private static Texture2D NoiseTexture(string key, int width, int height)
	{
		if (NoiseCache.TryGetValue(key, out Texture2D? cached))
		{
			return cached;
		}

		var rng = new Random(Seed(key));
		Image image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				byte r = (byte)rng.Next(256);
				byte g = (byte)rng.Next(256);
				byte b = (byte)rng.Next(256);
				image.SetPixel(x, y, new Color(r / 255f, g / 255f, b / 255f, 1f));
			}
		}

		Texture2D texture = ImageTexture.CreateFromImage(image);
		NoiseCache[key] = texture;
		return texture;
	}

	private static int Seed(string key)
	{
		int seed = 17;
		foreach (char c in key)
		{
			seed = unchecked(seed * 31 + c);
		}

		return seed;
	}
}
