namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round253 回归：进入战斗房时日志停在 NCombatRoom 创建后，WER/转储显示为 Godot SceneTree 删除队列期间的原生堆损坏。
	/// 本轮不把原生崩溃误归因于海克斯逻辑，而是加固本包涉及节点生命周期的入口：
	/// 地图打开仅在诅咒状态变化时刷新、跳过已入删除队列的节点；Intent Graph 兼容关闭时零状态读取；
	/// 一代卡图覆盖层与敌方 169 地图图标补丁不再改写正在销毁的节点。
	/// </summary>
	private static IEnumerable<string> CheckRound253Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label)
		{
			if (!ok)
			{
				errors.Add("round253: " + label);
			}
		}

		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string mapSource = Read(Path.Combine("src", "Map", "FireCurseMap.cs"));
		string mapPatchSource = Read(Path.Combine("src", "Map", "FireCurseMapPatches.cs"));
		string intentSource = Read(Path.Combine("src", "Compatibility", "IntentGraphRunicDomeCompat.cs"));
		string overlaySource = Read(Path.Combine("src", "Visual", "Gen1CardArtOverlay.cs"));
		string enemyHexSource = Read(Path.Combine("src", "EnemyHexes", "RzdiyHex165_186EnemyHexes.cs"));

		// 1) 地图打开：相同（种子/幕/敌我诅咒/火堆开关）状态下不再重复全图刷新；首次或状态变化才刷新。
		Check(FireCurseMap.IsNewMapOpenRefreshKey(null, "first"), "null previous key is always new");
		Check(!FireCurseMap.IsNewMapOpenRefreshKey("same", "same"), "identical map-open key must be skipped");
		Check(FireCurseMap.IsNewMapOpenRefreshKey("old", "new"), "changed map-open key must trigger one refresh");
		Check(FireCurseMap.BuildMapOpenRefreshKey(null) == "none", "null run yields sentinel key without touching Godot state");
		Check(mapSource.Contains("TryMarkMapOpenRefreshed", StringComparison.Ordinal) && mapSource.Contains("BuildMapOpenRefreshKey", StringComparison.Ordinal), "FireCurseMap exposes gated map-open refresh state");
		Check(mapSource.Contains("screen.IsQueuedForDeletion()", StringComparison.Ordinal) && mapSource.Contains("screen.IsInsideTree()", StringComparison.Ordinal), "FireCurseMap skips map refresh while the screen is leaving the tree");
		int mapOpenBody = mapPatchSource.IndexOf("class FireCurseMapOpenRefreshPatch", StringComparison.Ordinal);
		string mapOpenPatch = mapOpenBody >= 0 ? mapPatchSource[mapOpenBody..] : "";
		Check(mapOpenPatch.Contains("BuildMapOpenRefreshKey", StringComparison.Ordinal) && mapOpenPatch.Contains("TryMarkMapOpenRefreshed", StringComparison.Ordinal), "NMapScreen.Open postfix is gated by the refresh key");
		Check(mapOpenPatch.Contains("RefreshLocalMapPointVisuals(\"map-open\")", StringComparison.Ordinal), "NMapScreen.Open postfix still refreshes on first/changed state");

		// 2) Intent Graph 兼容：开关默认关闭时不得读取对局/遗物状态。
		int suppressingStart = intentSource.IndexOf("internal static bool IsSuppressing()", StringComparison.Ordinal);
		string suppressing = suppressingStart >= 0 ? intentSource[suppressingStart..] : "";
		int earlyReturn = suppressing.IndexOf("if (!FireCurseSettings.RunicDomeIntentGraphEnabled)", StringComparison.Ordinal);
		int hiddenLookup = suppressing.IndexOf("RzdiyHex118Rune.IsHiddenForLocalPlayer()", StringComparison.Ordinal);
		Check(earlyReturn >= 0 && hiddenLookup > earlyReturn, "Intent Graph compat returns before querying run/relic state while disabled");
		Check(IntentGraphRunicDomeRules.ShouldSuppress(false, true) == false && IntentGraphRunicDomeRules.ShouldSuppress(true, true) == true, "Intent Graph compat rule remains default-off");

		// 3) 一代卡图覆盖层：卡牌/卡体/目标子节点已排入删除队列时不再改层级与可见性。
		foreach (string marker in new[]
		{
			"card.IsQueuedForDeletion()",
			"body.IsQueuedForDeletion()",
			"existing.IsQueuedForDeletion()",
			"anchor.IsQueuedForDeletion()",
			"frame.IsQueuedForDeletion()",
			"portraitBorder.IsQueuedForDeletion()",
			"titleBanner.IsQueuedForDeletion()",
			"typePlaque.IsQueuedForDeletion()",
			"titleLabel.IsQueuedForDeletion()",
		})
		{
			Check(overlaySource.Contains(marker, StringComparison.Ordinal), $"gen1 overlay teardown guard missing {marker}");
		}

		// 4) 敌方 169（火堆诅咒地图图标）补丁同样避开正在销毁的地图节点。
		string enemy169Class = "";
		int enemy169Start = enemyHexSource.IndexOf("class RzdiyHex169EnemyPower", StringComparison.Ordinal);
		if (enemy169Start >= 0)
		{
			int nextClass = enemyHexSource.IndexOf("public sealed class RzdiyHex170EnemyRune", enemy169Start, StringComparison.Ordinal);
			enemy169Class = nextClass > enemy169Start ? enemyHexSource[enemy169Start..nextClass] : enemyHexSource[enemy169Start..];
		}
		Check(enemy169Class.Contains("__instance.IsQueuedForDeletion()", StringComparison.Ordinal) && enemy169Class.Contains("GodotObject.IsInstanceValid(__instance)", StringComparison.Ordinal), "enemy 169 map icon postfix skips queued/invalid map points");

		// 5) 本轮不应改变 0.1.60 的痛殴修复及 0.1.59 的火堆同步核心口径。
		Check(Read(Path.Combine("src", "Runes", "ThrashUpgradeRune.cs")).Contains("CardUpgradeRuneBase<Thrash>", StringComparison.Ordinal), "round252 Thrash footer fix retained");
		Check(Read(Path.Combine("src", "Map", "FireCurseEnemySyncPatches.cs")).Contains("TryConsumeLegacyHostPayload", StringComparison.Ordinal), "round251 legacy fire-curse payload guard retained");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}
