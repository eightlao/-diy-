namespace HextechRunesrzdiy180;

/// <summary>
/// 敌方「孤注一掷」默认禁用：新配置由 EnemyHexFlags.Disabled 自动生效；
/// 已经存在 rune_config.json 的玩家由这里做一次性迁移——把它的配置 ID 加入 disabled_monster_hex_ids 并保存，
/// 写完标记文件后不再重复（之后玩家仍可在配置菜单里手动启用它）。
/// </summary>
internal static class HextechGambitDefaultDisable
{
	internal const string ConfigId = "RZDIY_HEX119_RUNE";
	private const string LogTag = "GambitDefaultOff";
	private const string MarkerFileName = "rzdiy_gambit_default_disabled_v1.marker";

	internal static void ApplyOnce()
	{
		// 离线测试进程（HextechRunesrzdiy180.Tests）不碰用户配置：Godot 用户目录在纯 dotnet 进程里不可用。
		if (AppDomain.CurrentDomain.GetAssemblies().Any(static assembly => assembly.GetName().Name == "HextechRunesrzdiy180.Tests"))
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

			if (HextechInternals.GetRuneConfigurationSnapshot() is { } snapshot
				&& snapshot.GetType().GetProperty("DisabledMonsterHexIds")?.GetValue(snapshot) is HashSet<string> disabled)
			{
				if (disabled.Add(ConfigId))
				{
					if (HextechInternals.SaveRuneConfigurationSnapshot(snapshot))
					{
						PackLog.Info(LogTag, $"One-time default disable: added {ConfigId} to disabled_monster_hex_ids.");
					}
				}

				Directory.CreateDirectory(directory);
				File.WriteAllText(marker, "1\n");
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
