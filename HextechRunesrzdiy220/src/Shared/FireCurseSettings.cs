using System.Text.Json;
using System.Text.Json.Serialization;

namespace HextechRunesrzdiy220;

/// <summary>拓展包本机设置（「火堆诅咒」与「一代卡图」两个开关）。只影响本机画面/表现，不写入运行配置快照，也不参与联机同步。</summary>
/// <remarks>配置菜单里编辑的是待保存值，点「保存并关闭」才调用 <see cref="Save(bool, bool)"/>；取消不改本文件。
/// 读取失败或文件损坏时回到默认关闭，不覆盖原文件；旧版配置缺少 gen1_card_art_enabled 字段时按默认关闭处理。</remarks>
internal static class FireCurseSettings
{
	internal const bool DefaultEnabled = false;
	internal const bool DefaultGen1CardArtEnabled = false;
	private const string LogTag = "FireCurse";
	private const string ConfigFileName = "rzdiy220_config.json";
	private const int CurrentVersion = 2;

	private static readonly object SyncRoot = new();
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		WriteIndented = true,
		PropertyNameCaseInsensitive = true
	};

	private static bool? _enabled;
	private static bool? _gen1CardArtEnabled;

	/// <summary>当前已保存的「火堆诅咒」开关值。</summary>
	internal static bool Enabled
	{
		get
		{
			lock (SyncRoot)
			{
				EnsureLoaded();
				return _enabled!.Value;
			}
		}
	}

	/// <summary>当前已保存的「一代卡图」开关值（默认关闭；旧配置缺字段按关闭）。供卡牌外观补丁读取。</summary>
	internal static bool Gen1CardArtEnabled
	{
		get
		{
			lock (SyncRoot)
			{
				EnsureLoaded();
				return _gen1CardArtEnabled!.Value;
			}
		}
	}

	/// <summary>只保存「火堆诅咒」开关，另一个开关保持当前已保存值（兼容旧调用）。</summary>
	internal static void Save(bool enabled)
	{
		Save(enabled, Gen1CardArtEnabled);
	}

	/// <summary>保存两个开关值并更新内存缓存（配置菜单「保存并关闭」调用）。</summary>
	internal static void Save(bool enabled, bool gen1CardArtEnabled)
	{
		lock (SyncRoot)
		{
			_enabled = enabled;
			_gen1CardArtEnabled = gen1CardArtEnabled;
			try
			{
				string directory = GetDataDirectory();
				Directory.CreateDirectory(directory);
				string path = Path.Combine(directory, ConfigFileName);
				string tempPath = path + ".tmp";
				ConfigFile config = new()
				{
					ConfigVersion = CurrentVersion,
					FireCurseEnabled = enabled,
					Gen1CardArtEnabled = gen1CardArtEnabled
				};
				File.WriteAllText(tempPath, JsonSerializer.Serialize(config, JsonOptions));
				File.Move(tempPath, path, overwrite: true);
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"save failed: {ex.Message}");
			}
		}
	}

	private static void EnsureLoaded()
	{
		if (_enabled.HasValue && _gen1CardArtEnabled.HasValue)
		{
			return;
		}

		ConfigFile config = LoadConfig();
		_enabled = config.FireCurseEnabled;
		_gen1CardArtEnabled = config.Gen1CardArtEnabled;
	}

	private static ConfigFile LoadConfig()
	{
		ConfigFile defaults = new()
		{
			ConfigVersion = CurrentVersion,
			FireCurseEnabled = DefaultEnabled,
			Gen1CardArtEnabled = DefaultGen1CardArtEnabled
		};
		try
		{
			string path = Path.Combine(GetDataDirectory(), ConfigFileName);
			if (!File.Exists(path))
			{
				return defaults;
			}

			// 旧版配置（config_version 1）只有 fire_curse_enabled；缺少的新字段由属性默认值 false 补上。
			ConfigFile? config = JsonSerializer.Deserialize<ConfigFile>(File.ReadAllText(path), JsonOptions);
			return config ?? defaults;
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"load failed; using defaults: {ex.Message}");
			return defaults;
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

		[JsonPropertyName("gen1_card_art_enabled")]
		public bool Gen1CardArtEnabled { get; set; }
	}
}
