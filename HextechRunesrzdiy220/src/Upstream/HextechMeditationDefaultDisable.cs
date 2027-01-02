namespace HextechRunesrzdiy220;

/// <summary>
/// 玩家「冥想」（147）默认禁用：新配置由 PlayerRuneFlags.Disabled 自动生效；
/// 已经存在 rune_config.json 的玩家由这里做一次性迁移——把它的配置 ID 加入 disabled_player_rune_ids 并保存，
/// 写完标记文件后不再重复（之后玩家仍可在配置菜单里手动开启）。
/// </summary>
internal static class HextechMeditationDefaultDisable
{
	internal const string ConfigId = "RZDIY_HEX147_RUNE";
	internal const string MarkerFileName = "rzdiy_meditation_default_disabled_v1.marker";
	private const string LogTag = "MeditationDefaultOff";

	internal static bool AddToDisabledPlayerRuneIds(HashSet<string> disabled)
	{
		return disabled.Add(ConfigId);
	}

	internal static void ApplyOnce()
	{
		// 离线测试进程（HextechRunesrzdiy220.Tests）不碰用户配置：Godot 用户目录在纯 dotnet 进程里不可用。
		if (AppDomain.CurrentDomain.GetAssemblies().Any(static assembly => assembly.GetName().Name == "HextechRunesrzdiy220.Tests"))
		{
			return;
		}

		try
		{
			string directory = ResolveDataDirectory();
			string marker = Path.Combine(directory, MarkerFileName);
			if (File.Exists(marker))
			{
				return;
			}

			if (HextechInternals.GetRuneConfigurationSnapshot() is not { } snapshot)
			{
				return;
			}

			if (snapshot.GetType().GetProperty("DisabledPlayerRuneIds")?.GetValue(snapshot) is not HashSet<string> disabled)
			{
				return;
			}

			bool added = AddToDisabledPlayerRuneIds(disabled);
			if (added && !HextechInternals.SaveRuneConfigurationSnapshot(snapshot))
			{
				PackLog.Warn(LogTag, $"Default-disable migration could not save {ConfigId}; will retry next launch.");
				return;
			}

			Directory.CreateDirectory(directory);
			File.WriteAllText(marker, "1\n");
			if (added)
			{
				PackLog.Info(LogTag, $"One-time default disable: added {ConfigId} to disabled_player_rune_ids.");
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"Default-disable migration skipped: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static string ResolveDataDirectory()
	{
		try
		{
			string godotUserDir = Godot.OS.GetUserDataDir();
			if (!string.IsNullOrWhiteSpace(godotUserDir))
			{
				return Path.Combine(godotUserDir, "HextechRunes");
			}
		}
		catch
		{
			// Godot 用户目录不可用时退回每用户数据目录。
		}

		string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
		if (string.IsNullOrWhiteSpace(baseDir))
		{
			baseDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		}

		return Path.Combine(baseDir, "SlayTheSpire2", "HextechRunes");
	}
}
