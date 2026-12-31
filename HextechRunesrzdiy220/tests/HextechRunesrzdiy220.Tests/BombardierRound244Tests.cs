using System.Reflection;
using System.Text.Json;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using HextechRunesrzdiy220;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>round244/245 回归（0.1.54 GitHub 修订）：累计掉血在任何情况下都可保留多段欠账——存活/死亡炸弹占位不暂停、不裁剪，
	/// 一次大伤害跨多段保留溢出整段；每次掉血最多兑现一段，余下整段留待后续掉血逐段兑现。
	/// 爪牙敌人掉血不计入由 Power 层过滤（见 CheckRound245Rules）；仍满足累计触发、可反复、非固定档位、同时最多一只、无每场硬上限。</summary>
	private static IEnumerable<string> CheckRound244Rules()
	{
		static bool IlCalls(MethodBase? method, MethodBase? target)
		{
			if (method == null || target == null)
			{
				return false;
			}
			byte[]? il = method.GetMethodBody()?.GetILAsByteArray();
			if (il == null)
			{
				return false;
			}
			for (int i = 0; i <= il.Length - 5; i++)
			{
				if (il[i] is not (0x28 or 0x6F))
				{
					continue;
				}
				int token = BitConverter.ToInt32(il, i + 1);
				try
				{
					MethodBase? called = method.Module.ResolveMethod(token);
					if (called != null && called.Module == target.Module && called.MetadataToken == target.MetadataToken)
					{
						return true;
					}
				}
				catch (ArgumentException)
				{
				}
			}
			return false;
		}

		const int maxHp = 321;
		const int amount = 25;

		// 1) 实机时间线（321 血 / 25% = 80.25）：100 伤害召第 1 只（余 19.75）；炸弹存活时再掉 141 照常入账，保留 2 段欠账；
		//    占位 Wait 不清进度；清掉后 6 点打击兑现第 2 只（余 1 段），再 6 点打击兑现第 3 只，再 6 点才耗尽。
		var live = default(BombardierChargeState);
		_ = live.Observe(maxHp, 221, -100m);
		if (live.ReadyTriggers(maxHp, amount) != 1 || !live.TryConsumeTrigger(maxHp, amount) || live.ProgressHp != 19.75m)
		{
			yield return $"round244: 321->221 first trigger should consume one band and leave 19.75 HP, got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}
		_ = live.Observe(maxHp, 80, -141m);
		if (live.ProgressHp != 160.75m || live.ReadyTriggers(maxHp, amount) != 2)
		{
			yield return $"round244: 141 damage while gas bomb is alive must still accumulate and bank 2 bands (160.75/80.25), got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}
		if (BombardierRules.DecideAction(hasLiveGasBomb: true, hasDyingRevivingBomb: false, hasAnyDyingGasBomb: false, live.ReadyTriggers(maxHp, amount)) != BombardierAction.Wait || live.ProgressHp != 160.75m)
		{
			yield return $"round244: living bomb must Wait without pausing or trimming progress, got progress={live.ProgressHp}";
		}
		_ = live.Observe(maxHp, 74, -6m);
		if (live.ProgressHp != 166.75m || live.ReadyTriggers(maxHp, amount) != 2 || BombardierRules.DecideAction(hasLiveGasBomb: false, hasDyingRevivingBomb: false, hasAnyDyingGasBomb: false, 2) != BombardierAction.Summon || !live.TryConsumeTrigger(maxHp, amount) || live.ProgressHp != 86.5m || live.ReadyTriggers(maxHp, amount) != 1)
		{
			yield return $"round244: clearing bomb + 6 strike should consume exactly one banked band and keep another (86.5 left), got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}
		_ = live.Observe(maxHp, 68, -6m);
		if (live.ProgressHp != 92.5m || live.ReadyTriggers(maxHp, amount) != 1 || !live.TryConsumeTrigger(maxHp, amount) || live.ProgressHp != 12.25m || live.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: second clearing + 6 strike should consume the last banked band and leave 12.25 HP, got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}
		_ = live.Observe(maxHp, 62, -6m);
		if (live.ProgressHp != 18.25m || live.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: 6 more damage after all banked bands are spent must not summon, got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}

		// 2) 炸弹存活期间 121 次 1 点伤害照常累计（不暂停）；占位 Wait 仍保留 1 段可兑现 + 40.75 余量。
		var chip = default(BombardierChargeState);
		for (int hp = maxHp - 1; hp >= 200; hp--)
		{
			_ = chip.Observe(maxHp, hp, -1m);
		}
		if (chip.ProgressHp != 121m || chip.ReadyTriggers(maxHp, amount) != 1 || BombardierRules.DecideAction(true, false, false, 1) != BombardierAction.Wait)
		{
			yield return $"round244: 121 one-point hits while gas bomb is alive must accumulate to 121 HP (1 ready, 40.75 remainder) and Wait, got progress={chip.ProgressHp} ready={chip.ReadyTriggers(maxHp, amount)}";
		}

		// 3) 单次大伤害跨多段：321→80 有 241 HP（3 段）；每次兑现只扣一段，其余整段保留，后续 1 点伤害不得再增加欠账。
		var burst = default(BombardierChargeState);
		_ = burst.Observe(maxHp, 80, -241m);
		if (burst.ReadyTriggers(maxHp, amount) != 3 || !burst.TryConsumeTrigger(maxHp, amount) || burst.ProgressHp != 160.75m || burst.ReadyTriggers(maxHp, amount) != 2)
		{
			yield return $"round244: 321->80 burst must bank 3 bands and consume one leaving 160.75 HP (2 ready), got progress={burst.ProgressHp} ready={burst.ReadyTriggers(maxHp, amount)}";
		}
		if (!burst.TryConsumeTrigger(maxHp, amount) || burst.ProgressHp != 80.5m || burst.ReadyTriggers(maxHp, amount) != 1 || !burst.TryConsumeTrigger(maxHp, amount) || burst.ProgressHp != 0.25m || burst.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: remaining burst bands must be consumed one per event leaving 80.5 then 0.25 HP, got progress={burst.ProgressHp} ready={burst.ReadyTriggers(maxHp, amount)}";
		}
		_ = burst.Observe(maxHp, 79, -1m);
		if (burst.ProgressHp != 1.25m || burst.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: after burst bands are spent, 1 damage only adds 1 HP, got progress={burst.ProgressHp}";
		}

		// 4) 占位矩阵保留欠账：存活/普通死亡占位 Wait、待复活 BuffDyingBombs，进度均不清零；消费一段后仍留其余整段。
		var held = default(BombardierChargeState);
		_ = held.Observe(100, 50, -50m);
		_ = held.Observe(100, 30, -20m);
		if (held.ProgressHp != 70m || held.ReadyTriggers(100, 25) != 2 || BombardierRules.DecideAction(true, false, false, 2) != BombardierAction.Wait || BombardierRules.DecideAction(false, false, true, 2) != BombardierAction.Wait || BombardierRules.DecideAction(false, true, true, 2) != BombardierAction.BuffDyingBombs || held.ProgressHp != 70m)
		{
			yield return $"round244: occupancy matrix must Wait/BuffDyingBombs while keeping 70 HP (2 ready), got progress={held.ProgressHp} ready={held.ReadyTriggers(100, 25)}";
		}
		if (!held.TryConsumeTrigger(100, 25) || held.ProgressHp != 45m || held.ReadyTriggers(100, 25) != 1)
		{
			yield return $"round244: consuming one band while occupancy is active must leave 45 HP (1 ready), got progress={held.ProgressHp} ready={held.ReadyTriggers(100, 25)}";
		}

		// 5) 仍可反复触发、不是固定 25/50/75 档位一次性：每次 27 点掉血在 27%、54%、81% 各触发 1 次，只留余量。
		var cycles = default(BombardierChargeState);
		int[] cycleHp = [100, 73, 46, 19];
		decimal[] cycleRemainders = [2m, 4m, 6m];
		int cycleSummons = 0;
		for (int i = 1; i < cycleHp.Length; i++)
		{
			_ = cycles.Observe(100, cycleHp[i], cycleHp[i] - cycleHp[i - 1]);
			bool consumed = cycles.ReadyTriggers(100, 25) >= 1 && cycles.TryConsumeTrigger(100, 25);
			if (!consumed || cycles.ProgressHp != cycleRemainders[i - 1] || cycles.ReadyTriggers(100, 25) != 0)
			{
				yield return $"round244: rolling cycle {i} at -27 HP should trigger once and leave {cycleRemainders[i - 1]} HP, got progress={cycles.ProgressHp} ready={cycles.ReadyTriggers(100, 25)}";
			}
			else
			{
				cycleSummons++;
			}
		}
		if (cycleSummons != 3)
		{
			yield return $"round244: expected 3 repeatable rolling summons at 27/54/81% lost, got {cycleSummons}";
		}

		// 6) 回血仍按净缺口回退；部分回血后需重新累计满下一段。
		var partialHeal = default(BombardierChargeState);
		_ = partialHeal.Observe(100, 50, -50m);
		_ = partialHeal.TryConsumeTrigger(100, 25);
		_ = partialHeal.Observe(100, 60, 10m);
		if (partialHeal.ProgressHp != 15m || partialHeal.ReadyTriggers(100, 25) != 0)
		{
			yield return $"round244: heal 50->60 should leave 15 HP progress, got {partialHeal.ProgressHp}";
		}
		_ = partialHeal.Observe(100, 55, -5m);
		if (partialHeal.ReadyTriggers(100, 25) != 0)
		{
			yield return "round244: 5 damage after partial heal should not yet trigger";
		}
		_ = partialHeal.Observe(100, 50, -5m);
		if (partialHeal.ReadyTriggers(100, 25) != 1)
		{
			yield return "round244: another 5 damage should fill the band after partial heal";
		}

		// 7) 源码/IL：只保留 3 参 Observe；占位暂停、4 参 Observe、CapBelowThreshold、modulo 丢弃等 0.1.54 临时实现必须已删除。
		MethodInfo? observe3 = typeof(BombardierChargeState).GetMethod("Observe", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(decimal), typeof(decimal), typeof(decimal) }, null);
		MethodInfo? observe4 = typeof(BombardierChargeState).GetMethod("Observe", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(decimal), typeof(decimal), typeof(decimal), typeof(bool) }, null);
		MethodInfo? cap = typeof(BombardierChargeState).GetMethod("CapBelowThreshold", BindingFlags.Instance | BindingFlags.NonPublic);
		Type? stateMachine = typeof(BombardierEnemyPower).GetNestedTypes(BindingFlags.NonPublic).FirstOrDefault(static type => type.Name.Contains("AfterCurrentHpChanged", StringComparison.Ordinal));
		MethodInfo? moveNext = stateMachine?.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		MethodInfo? decideMethod = typeof(BombardierRules).GetMethod(nameof(BombardierRules.DecideAction), BindingFlags.Static | BindingFlags.NonPublic);
		MethodInfo? consumeMethod = typeof(BombardierChargeState).GetMethod("TryConsumeTrigger", BindingFlags.Instance | BindingFlags.NonPublic);
		MethodInfo? refundMethod = typeof(BombardierChargeState).GetMethod("RefundTrigger", BindingFlags.Instance | BindingFlags.NonPublic);
		if (observe3 == null || observe4 != null || cap != null || moveNext == null || !IlCalls(moveNext, observe3) || !IlCalls(moveNext, decideMethod) || !IlCalls(moveNext, consumeMethod) || !IlCalls(moveNext, refundMethod))
		{
			yield return "round244: AfterCurrentHpChanged must call 3-arg Observe/DecideAction/TryConsumeTrigger/RefundTrigger and must not expose 4-arg Observe or CapBelowThreshold";
		}
		string root = FindPackageDirectory();
		string rulesSource = File.ReadAllText(Path.Combine(root, "src", "EnemyHexes", "BombardierRules.cs"));
		string powerSource = File.ReadAllText(Path.Combine(root, "src", "EnemyHexes", "BombardierEnemyHex.cs"));
		foreach (string marker in new[] { "internal decimal Observe(decimal maxHp, decimal currentHp, decimal delta)", "_progressHp += previousRaw - cur;", "_progressHp -= threshold;", "TryConsumeTrigger", "RefundTrigger" })
		{
			if (!rulesSource.Contains(marker, StringComparison.Ordinal))
			{
				yield return $"round244: BombardierRules source missing multi-bank marker {marker}";
			}
		}
		foreach (string removed in new[] { "accumulateDamage", "CapBelowThreshold", "_progressHp %= threshold;", "if (accumulateDamage)", "炸弹占位中，本次掉血不计入下一段累计；" })
		{
			if (rulesSource.Contains(removed, StringComparison.Ordinal) || powerSource.Contains(removed, StringComparison.Ordinal))
			{
				yield return $"round244: obsolete 0.1.54 pause/discard symbol still present: {removed}";
			}
		}
	}

	/// <summary>round245 回归：0.1.54 GitHub 修订（版本号不变）——恢复任何情况下均可多段欠账；爪牙敌人（MinionPower）掉血不计入累计并清空进度；
	/// 11 语敌方炸弹人描述同步补充“爪牙敌人的掉血不计入累计”。</summary>
	private static IEnumerable<string> CheckRound245Rules()
	{
		string root = FindPackageDirectory();
		string powerSource = File.ReadAllText(Path.Combine(root, "src", "EnemyHexes", "BombardierEnemyHex.cs"));
		string rulesSource = File.ReadAllText(Path.Combine(root, "src", "EnemyHexes", "BombardierRules.cs"));

		// 1) 爪牙过滤必须在观测/累计之前：带 MinionPower 的敌人掉血直接清空进度并返回，不写日志也不入账。
		const string guardMarker = "if (creature.HasPower<MinionPower>())";
		int guard = powerSource.IndexOf(guardMarker, StringComparison.Ordinal);
		int observe = powerSource.IndexOf("_state.Observe(", StringComparison.Ordinal);
		if (guard < 0 || observe < 0 || guard > observe)
		{
			yield return "round245: MinionPower guard missing or placed after Observe";
		}
		else
		{
			string guardBlock = powerSource.Substring(guard, Math.Min(240, powerSource.Length - guard));
			if (!guardBlock.Contains("_state = default;", StringComparison.Ordinal) || !guardBlock.Contains("return;", StringComparison.Ordinal))
			{
				yield return "round245: MinionPower guard must clear _state and return before any accumulation/log";
			}
		}
		if (!powerSource.Contains("creature.Monster is GasBomb", StringComparison.Ordinal) || !powerSource.Contains("creature.HasPower<MinionPower>()", StringComparison.Ordinal))
		{
			yield return "round245: power must still exclude GasBomb and exclude MinionPower owners";
		}
		if (powerSource.Contains("HasPower<IllusionPower>() || creature.HasPower<MinionPower>()", StringComparison.Ordinal) || rulesSource.Contains("MinionPower", StringComparison.Ordinal))
		{
			yield return "round245: minion filter belongs in Power owner guard, not in pure rules or broad secondary-enemy check";
		}

		// 2) 编译后的异步状态机必须真的调用 Creature.HasPower<MinionPower>()。
		Type? stateMachine = typeof(BombardierEnemyPower).GetNestedTypes(BindingFlags.NonPublic).FirstOrDefault(static type => type.Name.Contains("AfterCurrentHpChanged", StringComparison.Ordinal));
		MethodInfo? moveNext = stateMachine?.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		MethodInfo? openHasPower = typeof(Creature).GetMethods(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault(static method => method.Name == "HasPower" && method.IsGenericMethodDefinition && method.GetGenericArguments().Length == 1);
		bool callsMinionGuard = false;
		byte[]? il = moveNext?.GetMethodBody()?.GetILAsByteArray();
		if (moveNext != null && il != null && openHasPower != null)
		{
			for (int i = 0; i <= il.Length - 5; i++)
			{
				if (il[i] is not (0x28 or 0x6F))
				{
					continue;
				}
				int token = BitConverter.ToInt32(il, i + 1);
				try
				{
					if (moveNext.Module.ResolveMethod(token) is MethodInfo called && called.IsGenericMethod && called.GetGenericMethodDefinition() == openHasPower && called.GetGenericArguments().Length == 1 && called.GetGenericArguments()[0] == typeof(MinionPower))
					{
						callsMinionGuard = true;
						break;
					}
				}
				catch (ArgumentException)
				{
				}
			}
		}
		if (!callsMinionGuard)
		{
			yield return "round245: AfterCurrentHpChanged IL must call Creature.HasPower<MinionPower>()";
		}

		// 3) 11 语敌方炸弹人描述：保留 50/25/15 与 1 个气态炸弹/同时 1 个，并明确爪牙的掉血不计入累计。
		(string Lang, string Minion, string NoCount)[] expectedTranslations =
		[
			("zhs", "爪牙", "不计入"),
			("eng", "Minion", "does not count"),
			("jpn", "ミニオン", "含まれない"),
			("kor", "하수인", "포함되지 않"),
			("esp", "esbirro", "no cuenta"),
			("spa", "Esbirro", "no cuenta"),
			("fra", "Sbire", "ne comptent pas"),
			("ptb", "Lacaio", "não conta"),
			("rus", "прислужник", "не учитывается"),
			("tha", "ลูกน้อง", "ไม่ถูกนับ"),
			("ara", "تابع", "تُحتسب")
		];
		foreach ((string lang, string minion, string noCount) in expectedTranslations)
		{
			string path = Path.Combine(root, "assets", "localization", lang, "relics.json");
			if (!File.Exists(path))
			{
				yield return $"round245: missing localization file {lang}";
				continue;
			}
			string? description = null;
			string? parseError = null;
			try
			{
				using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
				if (document.RootElement.TryGetProperty("bombardierRune.enemyDescription", out JsonElement value) && value.ValueKind == JsonValueKind.String)
				{
					description = value.GetString();
				}
			}
			catch (JsonException ex)
			{
				parseError = ex.Message;
			}
			if (parseError != null)
			{
				yield return $"round245: {lang}/relics.json is invalid JSON: {parseError}";
				continue;
			}
			if (description == null)
			{
				yield return $"round245: {lang} bombardierRune.enemyDescription missing";
				continue;
			}
			string compact = description.Replace(" ", string.Empty);
			if (!compact.Contains("50%", StringComparison.Ordinal) || !compact.Contains("25%", StringComparison.Ordinal) || !compact.Contains("15%", StringComparison.Ordinal) || !description.Contains(minion, StringComparison.Ordinal) || !description.Contains(noCount, StringComparison.Ordinal))
			{
				yield return $"round245: {lang} bombardierRune.enemyDescription must mention 50/25/15%, Minion term {minion}, and no-count phrase {noCount}";
			}
			if (lang != "zhs" && description.Contains("爪牙", StringComparison.Ordinal))
			{
				yield return $"round245: {lang} description unexpectedly contains Chinese 爪牙";
			}
		}
	}
}
