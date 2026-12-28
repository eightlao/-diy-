using System.Text.Json;
using System.Text.Json.Serialization;

namespace HextechRunesrzdiy220;

/// <summary>拓展包本机设置（目前只有「火堆诅咒」开关）。只影响本机画面/表现，不写入运行配置快照，也不参与联机同步。</summary>
/// <remarks>配置菜单里编辑的是待保存值，点「保存并关闭」才调用 <see cref="Save"/>；取消不改本文件。
/// 读取失败或文件损坏时回到默认关闭，不覆盖原文件。</remarks>
internal static class FireCurseSettings
{
	internal const bool DefaultEnabled = false;
	private const string LogTag = "FireCurse";
	private const string ConfigFileName = "rzdiy220_config.json";
	private const int CurrentVersion = 1;

	private static readonly object SyncRoot = new();
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		WriteIndented = true,
		PropertyNameCaseInsensitive = true
	};

	private static bool? _enabled;

	/// <summary>当前已保存的「火堆诅咒」开关值。</summary>
	internal static bool Enabled
	{
		get
		{
			lock (SyncRoot)
			{
				return _enabled ??= LoadEnabled();
			}
		}
	}

	/// <summary>保存开关值并更新内存缓存（配置菜单「保存并关闭」调用）。</summary>
	internal static void Save(bool enabled)
	{
		lock (SyncRoot)
		{
			_enabled = enabled;
			try
			{
				string directory = GetDataDirectory();
				Directory.CreateDirectory(directory);
				string path = Path.Combine(directory, ConfigFileName);
				string tempPath = path + ".tmp";
				ConfigFile config = new() { ConfigVersion = CurrentVersion, FireCurseEnabled = enabled };
				File.WriteAllText(tempPath, JsonSerializer.Serialize(config, JsonOptions));
				File.Move(tempPath, path, overwrite: true);
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"save failed: {ex.Message}");
			}
		}
	}

	private static bool LoadEnabled()
	{
		try
		{
			string path = Path.Combine(GetDataDirectory(), ConfigFileName);
			if (!File.Exists(path))
			{
				return DefaultEnabled;
			}

			ConfigFile? config = JsonSerializer.Deserialize<ConfigFile>(File.ReadAllText(path), JsonOptions);
			return config?.FireCurseEnabled ?? DefaultEnabled;
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"load failed; using default: {ex.Message}");
			return DefaultEnabled;
		}
	}

	private static string GetDataDirectory()
	{
		try
		{
			string godotUserDir = Godot.OS.GetUserDataDir();
			if (!string.IsNullOrWhiteSpace(godotUserDir))
			{
				return Path.Combine(godotUserDir, ModInfo.Id);
			}
		}
		catch
		{
			// Godot 用户目录不可用时回退到每用户数据目录。
		}

		string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
		if (string.IsNullOrWhiteSpace(baseDir))
		{
			baseDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		}

		return Path.Combine(baseDir, "SlayTheSpire2", ModInfo.Id);
	}

	private sealed class ConfigFile
	{
		[JsonPropertyName("config_version")]
		public int ConfigVersion { get; set; }

		[JsonPropertyName("fire_curse_enabled")]
		public bool FireCurseEnabled { get; set; }
	}
}
