namespace HextechRunesrzdiy220;

/// <summary>
/// 外部模组 Loadout 2 的已知兼容风险提示（只记日志，不改对方状态）。
/// round251 的 BugReport 显示：多人局读档后，Loadout 给遗物附加的
/// RelicModel_loadout_relic_modification_state_v1 只出现在部分客户端，
/// 房主的 current_run_mp.save 里没有；退出涅奥进入首场战斗时触发 RitsuLib 状态校验分歧并踢人。
/// 同一份日志在没有加载本拓展包的会话里也复现了完全相同的分歧，因此这是 Loadout 侧的同步问题。
/// 另外 Loadout 0.6.5 的 HextechRunesInterop 仍引用 HextechRunes 0.11.0 已不存在的
/// HextechCatalog.GetPlayerRuneRaritySortOrder，BaseLib 生成互操作时也会记一条错误。
/// </summary>
internal static class LoadoutCompatAdvisory
{
	private const string LogTag = "Compat";
	private static bool _logged;

	internal static void LogIfLoaded()
	{
		if (_logged)
		{
			return;
		}

		_logged = true;
		try
		{
			bool loadoutLoaded = AppDomain.CurrentDomain.GetAssemblies()
				.Any(static assembly => string.Equals(assembly.GetName().Name, "Loadout", StringComparison.OrdinalIgnoreCase));
			if (!loadoutLoaded)
			{
				return;
			}

			PackLog.Info(LogTag, "检测到 Loadout 2：其遗物修改状态（RelicModel_loadout_relic_modification_state_v1）由 Loadout 自行维护，不随房主读档同步；多人读档后若各端不一致，会在 RitsuLib 状态校验时被判定分歧。另有 Loadout 0.6.5 的 HextechRunesInterop 引用已不存在的 HextechCatalog.GetPlayerRuneRaritySortOrder（BaseLib 启动日志会报一条错误）。这些属于外部模组兼容问题；本包已避免自身触发重进流程，若仍需读档，请让全体玩家使用相同的 Loadout 数据和版本，或暂时关闭 Loadout 的遗物修改。");
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"Loadout compatibility advisory failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}