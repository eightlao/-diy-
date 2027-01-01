using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.GameActions;
using HextechRunes;
using HextechRunesrzdiy220;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round251 回归：火堆诅咒（169）开关改为随幕掷骰载荷尾部同步，不再用同一 choiceId 追加第二条选择结果。
	/// 原版 PlayerChoiceSynchronizer 每个 choiceId 只允许一条结果；同 ID 重发会破坏先到的幕掷骰缓冲，
	/// 让尚未开始等待的客户端永远等不到 ActRoll（队友没有海克斯选择界面，重进后才恢复）。
	/// </summary>
	private static IEnumerable<string> CheckRound251Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label)
		{
			if (!ok)
			{
				errors.Add("round251: " + label);
			}
		}

		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string syncSource = Read(Path.Combine("src", "Shared", "FireCurseEnemySync.cs"));
		string patchSource = Read(Path.Combine("src", "Map", "FireCurseEnemySyncPatches.cs"));

		// 1) 同步实现不得再发第二条同 choiceId 结果，也不能占用新 choiceId。
		Check(!syncSource.Contains("SyncLocalChoice", StringComparison.Ordinal), "sync must not call SyncLocalChoice");
		Check(!syncSource.Contains("PlayerChoiceReceived", StringComparison.Ordinal), "sync must not rely on the second choice event");
		Check(!syncSource.Contains("ReserveChoiceId", StringComparison.Ordinal), "sync must not reserve a new choice id");
		Check(!patchSource.Contains("SendHostSetting", StringComparison.Ordinal) && !patchSource.Contains("BeginReceive", StringComparison.Ordinal), "old duplicate-choice patches must be gone");
		Check(patchSource.Contains("AppendToActRoll", StringComparison.Ordinal) && patchSource.Contains("TryReadFromActRoll", StringComparison.Ordinal), "act-roll encode/decode patches must use the embedded tail");
		Check(patchSource.Contains("CreateActRollMethod", StringComparison.Ordinal) && patchSource.Contains("TryDecodeActRollMethod", StringComparison.Ordinal), "patches must target the act-roll codec");
		Check(patchSource.Contains("TryConsumeLegacyHostPayload", StringComparison.Ordinal) && patchSource.Contains("OnReceivePlayerChoice", StringComparison.Ordinal), "legacy duplicate-choice guard must be installed");

		// 2) 尾部追加与解析：只在末尾识别；前缀（本体字段）保持不变；重复追加无副作用。
		int[] baseActRoll = [1213748306, 1, 0, 1, 132, 0, 6, 6, 6, -4, 20, 805455440, -3, 26, 27, 72, 101, 120, 116, 101, 99, 104, 82, 117, 110, 101, 115, 1, 15];
		Check(!FireCurseEnemySync.TryReadFromActRollPayload(baseActRoll, 0, out _), "plain base payload must not be read as embedded flag");
		PlayerChoiceResult result = PlayerChoiceResult.FromIndexes([.. baseActRoll]);
		Check(FireCurseEnemySync.AppendToActRoll(result, 0, true), "append flag to act-roll result");
		Check(FireCurseEnemySync.AppendToActRoll(result, 0, false) == false, "second append must be a no-op");
		Check(result.AsIndexes().Count == baseActRoll.Length + 4, "append must add exactly 4 ints");
		Check(result.AsIndexes().Take(baseActRoll.Length).SequenceEqual(baseActRoll), "base act-roll fields must be untouched");
		Check(FireCurseEnemySync.TryReadFromActRoll(result, 0, out bool readEnabled) && readEnabled, "embedded flag true round-trips");
		Check(!FireCurseEnemySync.TryReadFromActRoll(result, 1, out _), "embedded flag must match act index");
		Check(FireCurseEnemySync.TryReadFromActRollPayload([.. baseActRoll, FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 0, 0], 0, out bool falseEnabled) && !falseEnabled, "embedded flag false round-trips");
		Check(!FireCurseEnemySync.TryReadFromActRollPayload([.. baseActRoll, FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 0, 2], 0, out _), "invalid embedded flag rejected");
		Check(!FireCurseEnemySync.TryParsePayload([..baseActRoll, FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 0, 1], out _, out _), "legacy parser only accepts the 4-int payload");
		Check(FireCurseEnemySync.TryParsePayload([FireCurseEnemySync.EnemySyncMagic, FireCurseEnemySync.EnemySyncVersion, 3, 1], out int legacyAct, out bool legacyEnabled) && legacyAct == 3 && legacyEnabled, "legacy payload still parses");

		// 3) 真实编解码：本体解码器遇到尾部追加仍成功，且新客户端能从同一载荷读出开关。
		if (HextechInternals.CreateActRollMethod != null && HextechInternals.TryDecodeActRollMethod != null)
		{
			Type? configType = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechRuneConfiguration");
			MethodInfo? defaultSnapshot = configType?.GetMethod("GetDefaultSnapshot", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			object? snapshot = defaultSnapshot?.Invoke(null, null);
			Check(snapshot != null, "default run configuration snapshot available for act-roll codec test");
			if (snapshot != null)
			{
				object? created = HextechInternals.CreateActRollMethod.Invoke(null, [0, HextechRarityTier.Gold, null, false, (IReadOnlyList<int>)new List<int> { 6, 6, 6 }, (IReadOnlySet<string>)new HashSet<string>(), snapshot]);
				Check(created is PlayerChoiceResult, "base CreateActRoll returns an Index result");
				if (created is PlayerChoiceResult actRoll)
				{
					int plainLength = actRoll.AsIndexes().Count;
					Check(FireCurseEnemySync.AppendToActRoll(actRoll, 0, true), "append marker to real act-roll payload");
					object?[] decodeArgs = [actRoll, 0, null, null, null, null, null, null];
					object? decoded = HextechInternals.TryDecodeActRollMethod.Invoke(null, decodeArgs);
					Check(decoded is true, "base act-roll decoder still succeeds with the appended tail (old client compatibility)");
					Check(actRoll.AsIndexes().Count == plainLength + 4, "appended tail remains in the same single result");
					Check(FireCurseEnemySync.TryReadFromActRoll(actRoll, 0, out bool decodedFlag) && decodedFlag, "new client reads the embedded flag from the decoded act-roll");
				}
			}
		}
		else
		{
			Check(false, "act-roll codec targets must be available for integration test");
		}

		// 3) 反射目标与补丁安装（含旧版同 ID 载荷的前缀守卫）。
		Check(HextechInternals.CreateActRollMethod != null && HextechInternals.TryDecodeActRollMethod != null, "act-roll codec targets bound");
		Check(HextechInternals.SendHostActRoll != null && HextechInternals.ReceiveHostActRoll != null, "legacy act-roll hooks still resolve (kept for other patches)");
		if (HextechInternals.CreateActRollMethod != null)
		{
			Patches? info = Harmony.GetPatchInfo(HextechInternals.CreateActRollMethod);
			Check(info?.Postfixes.Any(static p => p.PatchMethod.DeclaringType == typeof(FireCurseActRollEncodePatch)) == true, "encode postfix installed");
		}
		if (HextechInternals.TryDecodeActRollMethod != null)
		{
			Patches? info = Harmony.GetPatchInfo(HextechInternals.TryDecodeActRollMethod);
			Check(info?.Postfixes.Any(static p => p.PatchMethod.DeclaringType == typeof(FireCurseActRollDecodePatch)) == true, "decode postfix installed");
		}
		MethodBase? receiveChoice = AccessTools.Method(typeof(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceSynchronizer), "OnReceivePlayerChoice");
		Patches? guardInfo = receiveChoice == null ? null : Harmony.GetPatchInfo(receiveChoice);
		Check(guardInfo?.Prefixes.Any(static p => p.PatchMethod.DeclaringType == typeof(FireCurseLegacyChoiceGuardPatch)) == true, "legacy duplicate-choice guard installed");

		// 4) Loadout 外部兼容提示（只记日志，不改对方状态）。
		string advisorySource = Read(Path.Combine("src", "Compat", "LoadoutCompatAdvisory.cs"));
		foreach (string marker in new[] { "RelicModel_loadout_relic_modification_state_v1", "GetPlayerRuneRaritySortOrder" })
		{
			Check(advisorySource.Contains(marker, StringComparison.Ordinal), $"Loadout advisory missing marker: {marker}");
		}
		Check(Read(Path.Combine("src", "ModEntry.cs")).Contains("LoadoutCompatAdvisory.LogIfLoaded()", StringComparison.Ordinal), "Loadout advisory must be called at startup");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}