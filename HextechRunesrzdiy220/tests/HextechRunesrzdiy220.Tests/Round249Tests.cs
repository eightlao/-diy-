using System.Reflection;
using System.Text.Json;
using HarmonyLib;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using HextechRunesrzdiy220;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>round249 回归：
	/// 1) 悲伤手风琴改为战斗开始（第一回合起手牌抽完后）选择手牌 2 张变悲伤，不再从牌库选牌；
	/// 2) 嘹亮号获得全部旋律后移除所有旋律（AfterCardPlayedLate），文本与 11 语同步；
	/// 3) 多人时敌方诅咒项链（169）火堆版以房主开关为准（随 act-roll 同步），我方 117 仍按本机开关。</summary>
	private static IEnumerable<string> CheckRound249Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label)
		{
			if (!ok)
			{
				errors.Add("round249: " + label);
			}
		}

		string root = FindPackageDirectory();
		string runeSource = File.ReadAllText(Path.Combine(root, "src", "Runes", "RzdiyHex173_188Runes.cs"));
		string Block(string startMarker, string endMarker)
		{
			int start = runeSource.IndexOf(startMarker, StringComparison.Ordinal);
			if (start < 0)
			{
				return string.Empty;
			}
			int end = runeSource.IndexOf(endMarker, start + startMarker.Length, StringComparison.Ordinal);
			return end > start ? runeSource.Substring(start, end - start) : string.Empty;
		}

		// 1) 悲伤手风琴：手牌 + 首回合 + 每场一次 + 仍给能量。
		string block174 = Block("public sealed class RzdiyHex174Rune", "public sealed class RzdiyHex175Rune");
		Check(block174.Length > 0, "RzdiyHex174Rune block missing");
		if (block174.Length > 0)
		{
			Check(block174.Contains("PileType.Hand.GetPile(Owner).Cards", StringComparison.Ordinal), "174 must select candidates from hand");
			Check(block174.Contains("CardSelectCmd.FromHand(", StringComparison.Ordinal), "174 must use CardSelectCmd.FromHand");
			Check(!block174.Contains("FromDeckGeneric", StringComparison.Ordinal) && !block174.Contains("Owner.Deck.Cards", StringComparison.Ordinal), "174 must not select from deck");
			Check(block174.Contains("player.PlayerCombatState?.TurnNumber != 1", StringComparison.Ordinal), "174 must trigger only on the first player turn");
			Check(block174.Contains("CombatManager.Instance.IsOverOrEnding", StringComparison.Ordinal), "174 must skip when combat is ending");
			Check(block174.Contains("_transformed", StringComparison.Ordinal) && block174.Contains("BeforeCombatStart", StringComparison.Ordinal), "174 must keep once-per-combat reset");
			Check(block174.Contains("PlayerCmd.GainEnergy(1m, Owner)", StringComparison.Ordinal), "174 must keep +1 energy every turn");
			Check(block174.Contains("CreateFixedReplacementTransformation(card, Owner.RunState.CreateCard<Sadness>(Owner))", StringComparison.Ordinal) && block174.Contains("CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout)", StringComparison.Ordinal), "174 transform must stay fixed Sadness");
			Check(block174.Contains("choiceContext,", StringComparison.Ordinal) && block174.Contains("this);", StringComparison.Ordinal), "174 FromHand must pass choiceContext and source");
		}

		// 2) 嘹亮号：AfterCardPlayedLate 移除所有旋律，保留状态牌/负面效果处理。
		string block176 = Block("public sealed class RzdiyHex176Rune", "public sealed class RzdiyHex177Rune");
		Check(block176.Length > 0, "RzdiyHex176Rune block missing");
		if (block176.Length > 0)
		{
			int lateIndex = block176.IndexOf("AfterCardPlayedLate", StringComparison.Ordinal);
			int loseIndex = block176.IndexOf("MelodyCmd.LoseAll(Owner)", StringComparison.Ordinal);
			Check(lateIndex >= 0 && loseIndex > lateIndex, "176 must call MelodyCmd.LoseAll inside AfterCardPlayedLate");
			Check(block176.Split("MelodyCmd.LoseAll(Owner)", StringSplitOptions.None).Length == 2, "176 should have exactly one MelodyCmd.LoseAll call");
			Check(block176.Contains("ReferenceEquals(_pendingMelodyReset, cardPlay)", StringComparison.Ordinal), "176 must remove melodies only for the triggering play");
			Check(block176.Contains("_pendingMelodyReset = cardPlay", StringComparison.Ordinal), "176 must remember the triggering play for the late hook");
			Check(block176.Contains("AllMelodiesCompletion(cardPlay)", StringComparison.Ordinal) && block176.Contains("_paid.Add((combatState.TurnNumber, completion))", StringComparison.Ordinal), "176 must keep per-completion payout");
			Check(block176.Contains("combatState.AllCards.Where(static card => card.Type == CardType.Status", StringComparison.Ordinal), "176 must exhaust Status cards across all combat piles");
			Check(!block176.Contains("combatState.Hand.Cards.Where(static card => card.Type == CardType.Status", StringComparison.Ordinal), "176 must not limit status exhaust to hand");
			Check(block176.Contains("card.Pile?.Type != PileType.Exhaust", StringComparison.Ordinal), "176 must skip already exhausted status cards");
			Check(block176.Contains("CardCmd.Exhaust(", StringComparison.Ordinal) && block176.Contains("PowerCmd.Remove(power)", StringComparison.Ordinal), "176 must keep status exhaust and debuff removal");
		}

		// 3) 11 语：174 明确手牌；176 加入移除所有旋律。
		string[] languages = ["ara", "eng", "esp", "fra", "jpn", "kor", "ptb", "rus", "spa", "tha", "zhs"];
		string zhs174 = "战斗开始时，选择你[gold]手牌[/gold]中的[blue]2[/blue]张牌，将其[gold]变化[/gold]为[gold]悲伤[/gold]。在你的回合开始时，额外获得[blue]1[/blue]点能量。";
		string eng174 = "At the start of combat, choose [blue]2[/blue] cards in your [gold]Hand[/gold] and transform them into [gold]Sadness[/gold]. At the start of your turn, gain [blue]1[/blue] extra Energy.";
		string zhs176 = "每当你获得全部[gold]旋律[/gold]时，移除你的所有[gold]旋律[/gold]，[gold]消耗[/gold]你的所有[gold]状态牌[/gold]，并移除你身上的所有[gold]负面效果[/gold]。";
		string eng176 = "Whenever you gain all [gold]melodies[/gold], remove all your [gold]melodies[/gold], [gold]Exhaust[/gold] all your [gold]Status[/gold] cards and remove all [gold]debuffs[/gold] from yourself.";
		foreach (string language in languages)
		{
			string path = Path.Combine(root, "assets", "localization", language, "relics.json");
			string? description174 = null;
			string? description176 = null;
			string? parseError = null;
			try
			{
				using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
				if (document.RootElement.TryGetProperty("RZDIY_HEX174_RUNE.description", out JsonElement value174) && value174.ValueKind == JsonValueKind.String)
				{
					description174 = value174.GetString();
				}
				if (document.RootElement.TryGetProperty("RZDIY_HEX176_RUNE.description", out JsonElement value176) && value176.ValueKind == JsonValueKind.String)
				{
					description176 = value176.GetString();
				}
			}
			catch (JsonException ex)
			{
				parseError = ex.Message;
			}
			if (parseError != null)
			{
				yield return $"round249: {language}/relics.json is invalid JSON: {parseError}";
				continue;
			}
			string expected174 = language == "zhs" ? zhs174 : eng174;
			string expected176 = language == "zhs" ? zhs176 : eng176;
			if (description174 != expected174)
			{
				yield return $"round249: {language} 174 description mismatch: {description174 ?? "missing"}";
			}
			if (description176 != expected176)
			{
				yield return $"round249: {language} 176 description mismatch: {description176 ?? "missing"}";
			}
		}

		// 4) 火堆诅咒：敌方 169 采用房主同步值；117 保留本机值；开关写入幕掷骰载荷尾部，不再同 choiceId 重发第二条结果。
		string syncSource = File.ReadAllText(Path.Combine(root, "src", "Shared", "FireCurseEnemySync.cs"));
		foreach (string marker in new[] { "AppendToActRoll", "TryReadFromActRollPayload", "TryParsePayload", "ChooseEnemyFireCurse", "ResolveEnemyFireCurseEnabled", "IsEnemyFireCursePayload", "EnemySyncMagic", "EnemySyncVersion", "ReferenceEquals(_trackedRun, run)" })
		{
			Check(syncSource.Contains(marker, StringComparison.Ordinal), $"FireCurseEnemySync missing marker: {marker}");
		}
		Check(!syncSource.Contains("SyncLocalChoice", StringComparison.Ordinal) && !syncSource.Contains("PlayerChoiceReceived", StringComparison.Ordinal), "FireCurseEnemySync must not send a second result under the act-roll choice id");
		Check(!syncSource.Contains("ReserveChoiceId", StringComparison.Ordinal), "FireCurseEnemySync must not reserve new choice ids (keeps act-roll choice sequence compatible)");
		Check(FireCurseEnemySync.ChooseEnemyFireCurse(isClient: true, hasHostValue: true, hostValue: true, localValue: false), "client adopts host true over local false");
		Check(!FireCurseEnemySync.ChooseEnemyFireCurse(isClient: true, hasHostValue: true, hostValue: false, localValue: true), "client adopts host false over local true");
		Check(FireCurseEnemySync.ChooseEnemyFireCurse(isClient: true, hasHostValue: false, hostValue: true, localValue: false) == false, "client falls back to local when host value missing");
		Check(FireCurseEnemySync.ChooseEnemyFireCurse(isClient: false, hasHostValue: true, hostValue: false, localValue: true), "host ignores synced value and uses local");
		Check(FireCurseEnemySync.IsEnemyFireCursePayload([FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 2, 1], 2, out bool payloadTrue) && payloadTrue, "enemy fire curse payload true marker accepted");
		Check(FireCurseEnemySync.IsEnemyFireCursePayload([FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 2, 0], 2, out bool payloadFalse) && !payloadFalse, "enemy fire curse payload false marker accepted");
		Check(!FireCurseEnemySync.IsEnemyFireCursePayload([0x48585452, 1, 2, 0, 0, 0, 1], 2, out _), "base act-roll Index payload must not be mistaken for enemy fire curse setting");
		Check(!FireCurseEnemySync.IsEnemyFireCursePayload([FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 1, 1], 2, out _), "wrong-act enemy fire curse payload rejected");
		Check(!FireCurseEnemySync.IsEnemyFireCursePayload([FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 2, 2], 2, out _), "invalid enemy fire curse flag rejected");
		Check(!FireCurseEnemySync.IsEnemyFireCursePayload(null, 2, out _), "null payload rejected");
		// 新载荷：尾部 [标记,版本,幕号,0/1]，旧版没有该段；独立旧载荷仍可解析。
		int[] plainActRoll = [0x48585452, 1, 0, 1, 0, 0, 0, 0, -1];
		Check(!FireCurseEnemySync.TryReadFromActRollPayload(plainActRoll, 0, out _), "base act-roll payload without tail has no fire curse flag");
		List<int> embeddedActRoll = [.. plainActRoll, FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 0, 1];
		Check(FireCurseEnemySync.TryReadFromActRollPayload(embeddedActRoll, 0, out bool embeddedEnabled) && embeddedEnabled, "embedded fire curse tail is read");
		Check(!FireCurseEnemySync.TryReadFromActRollPayload(embeddedActRoll, 1, out _), "embedded fire curse tail must match act index");
		Check(!FireCurseEnemySync.TryReadFromActRollPayload([.. embeddedActRoll, 0], 0, out _), "tail is only recognized at the exact end of the payload");
		Check(FireCurseEnemySync.TryParsePayload([FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 2, 0], out int legacyAct, out bool legacyEnabled) && legacyAct == 2 && !legacyEnabled, "legacy marker payload parses act and flag");
		PlayerChoiceResult appended = PlayerChoiceResult.FromIndexes([.. plainActRoll]);
		Check(FireCurseEnemySync.AppendToActRoll(appended, 0, true), "marker tail can be appended to an act-roll result");
		Check(!FireCurseEnemySync.AppendToActRoll(appended, 0, true), "marker tail is not appended twice");
		Check(FireCurseEnemySync.TryReadFromActRoll(appended, 0, out bool appendedEnabled) && appendedEnabled, "appended result round-trips through PlayerChoiceResult");
		Check(appended.AsIndexes().Take(plainActRoll.Length).SequenceEqual(plainActRoll), "appending the tail leaves the base act-roll payload untouched");

		string mapSource = File.ReadAllText(Path.Combine(root, "src", "Map", "FireCurseMap.cs"));
		foreach (string marker in new[] { "FireCurseEnemySync.ResolveEnemyFireCurseEnabled", "IsPlayerCurseNecklaceActive", "IsEnemyCurseNecklaceActive", "IsEnemyCampfireCurseEnabled" })
		{
			Check(mapSource.Contains(marker, StringComparison.Ordinal), $"FireCurseMap missing marker: {marker}");
		}
		Check(mapSource.Contains("FireCurseSettings.Enabled && IsPlayerCurseNecklaceActive(runState)", StringComparison.Ordinal) && mapSource.Contains("IsEnemyCampfireCurseEnabled(runState) && IsEnemyCurseNecklaceActive(runState)", StringComparison.Ordinal), "IsCampfireCurseActive must combine local 117 and host-synced enemy 169");

		string enemySource = File.ReadAllText(Path.Combine(root, "src", "EnemyHexes", "RzdiyHex165_186EnemyHexes.cs"));
		int enemy169Start = enemySource.IndexOf("public sealed class RzdiyHex169EnemyPower", StringComparison.Ordinal);
		int enemy169End = enemySource.IndexOf("public sealed class RzdiyHex170EnemyRune", enemy169Start >= 0 ? enemy169Start : 0, StringComparison.Ordinal);
		string enemy169Block = enemy169Start >= 0 && enemy169End > enemy169Start ? enemySource.Substring(enemy169Start, enemy169End - enemy169Start) : string.Empty;
		Check(enemy169Block.Contains("FireCurseMap.IsEnemyCampfireCurseEnabled(runState)", StringComparison.Ordinal), "169 map icon patch must use host-synced enemy fire curse setting");
		Check(!enemy169Block.Contains("FireCurseSettings.Enabled", StringComparison.Ordinal), "169 map icon patch must not read local setting directly");

		string rune117Source = File.ReadAllText(Path.Combine(root, "src", "Runes", "RzdiyHex117Rune.cs"));
		Check(rune117Source.Contains("ShouldHideNormalMapPointByPlayerCurse(__instance.Point.PointType, FireCurseSettings.Enabled)", StringComparison.Ordinal), "117 stays on local fire curse setting");

		string descSource = File.ReadAllText(Path.Combine(root, "src", "UI", "FireCurseDescriptionPatch.cs"));
		Check(descSource.Contains("EnemyKeys", StringComparison.Ordinal) && descSource.Contains("FireCurseMap.IsEnemyCampfireCurseEnabled(RunManager.Instance?.DebugOnlyGetState())", StringComparison.Ordinal) && descSource.Contains(": FireCurseSettings.Enabled", StringComparison.Ordinal), "enemy 169 description must use synced host setting; 117 keeps local");

		string patchSource = File.ReadAllText(Path.Combine(root, "src", "Map", "FireCurseMapPatches.cs"));
		Check(patchSource.Contains("ShouldClearDrawingsForEnemySelection(FireCurseMap.IsEnemyCampfireCurseEnabled(runState), __state, isActiveAfter)", StringComparison.Ordinal), "enemy selection drawing-clear must use host-synced enemy setting");

		Check(HextechInternals.CreateActRollMethod != null && HextechInternals.TryDecodeActRollMethod != null, "base act-roll codec methods must resolve for fire curse sync");
		if (HextechInternals.CreateActRollMethod != null)
		{
			Patches? info = Harmony.GetPatchInfo(HextechInternals.CreateActRollMethod);
			Check(info != null && info.Postfixes.Any(static p => p.PatchMethod.DeclaringType == typeof(FireCurseActRollEncodePatch)), "fire curse act-roll encode postfix not installed");
		}
		if (HextechInternals.TryDecodeActRollMethod != null)
		{
			Patches? info = Harmony.GetPatchInfo(HextechInternals.TryDecodeActRollMethod);
			Check(info != null && info.Postfixes.Any(static p => p.PatchMethod.DeclaringType == typeof(FireCurseActRollDecodePatch)), "fire curse act-roll decode postfix not installed");
		}
		MethodBase? receiveChoice = AccessTools.Method(typeof(PlayerChoiceSynchronizer), "OnReceivePlayerChoice");
		Patches? guardInfo = receiveChoice == null ? null : Harmony.GetPatchInfo(receiveChoice);
		Check(guardInfo != null && guardInfo.Prefixes.Any(static p => p.PatchMethod.DeclaringType == typeof(FireCurseLegacyChoiceGuardPatch)), "fire curse legacy duplicate-choice guard prefix not installed");
		PackPatchAttribute? encodeMeta = typeof(FireCurseActRollEncodePatch).GetCustomAttribute<PackPatchAttribute>();
		PackPatchAttribute? decodeMeta = typeof(FireCurseActRollDecodePatch).GetCustomAttribute<PackPatchAttribute>();
		PackPatchAttribute? guardMeta = typeof(FireCurseLegacyChoiceGuardPatch).GetCustomAttribute<PackPatchAttribute>();
		Check(encodeMeta?.Id == "shared.fire-curse.act-roll-encode" && encodeMeta.Optional, "encode patch metadata expected shared.fire-curse.act-roll-encode (Optional)");
		Check(decodeMeta?.Id == "shared.fire-curse.act-roll-decode" && decodeMeta.Optional, "decode patch metadata expected shared.fire-curse.act-roll-decode (Optional)");
		Check(guardMeta?.Id == "shared.fire-curse.legacy-choice-guard" && guardMeta.Optional, "guard patch metadata expected shared.fire-curse.legacy-choice-guard (Optional)");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}
