using System.Text.Json;
using System.Text.Json.Serialization;

namespace HextechRunesrzdiy220;

/// <summary>拓展包本机设置（「火堆诅咒」「一代卡图」「符文圆顶意图状态机兼容」三个开关）。只影响本机画面/表现，不写入运行配置快照。
/// 火堆诅咒：我方 117 全程按本机开关；多人时敌方 169 的火堆版以房主开关为准，由 <see cref="FireCurseEnemySync"/> 在每幕 act-roll 后随既有选择消息同步，不改运行配置或 choiceId 序列。</summary>
/// <remarks>配置菜单里编辑的是待保存值，点「保存并关闭」才调用 <see cref="Save(bool, bool, bool)"/>；取消不改本文件。
/// 读取失败或文件损坏时回到默认关闭，不覆盖原文件；旧版配置缺少的新字段均按默认关闭处理。</remarks>
internal static class FireCurseSettings
{
	internal const bool DefaultEnabled = false;
	internal const bool DefaultGen1CardArtEnabled = false;
	internal const bool DefaultRunicDomeIntentGraphEnabled = false;
	private const string LogTag = "FireCurse";
	private const string ConfigFileName = "rzdiy220_config.json";
	private const int CurrentVersion = 3;

	private static readonly object SyncRoot = new();
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		WriteIndented = true,
		PropertyNameCaseInsensitive = true
	};

	private static bool? _enabled;
	private static bool? _gen1CardArtEnabled;
	private static bool? _runicDomeIntentGraphEnabled;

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

	/// <summary>当前已保存的「符文圆顶是否启用意图状态机兼容」开关值（默认关闭；旧配置缺字段按关闭）。</summary>
	internal static bool RunicDomeIntentGraphEnabled
	{
		get
		{
			lock (SyncRoot)
			{
				EnsureLoaded();
				return _runicDomeIntentGraphEnabled!.Value;
			}
		}
	}

	/// <summary>只保存「火堆诅咒」开关，其余开关保持当前已保存值（兼容旧调用）。</summary>
	internal static void Save(bool enabled)
	{
		Save(enabled, Gen1CardArtEnabled, RunicDomeIntentGraphEnabled);
	}

	/// <summary>保存「火堆诅咒」「一代卡图」两个开关，意图状态机兼容开关保持当前已保存值（兼容旧调用）。</summary>
	internal static void Save(bool enabled, bool gen1CardArtEnabled)
	{
		Save(enabled, gen1CardArtEnabled, RunicDomeIntentGraphEnabled);
	}

	/// <summary>保存三个开关值并更新内存缓存（配置菜单「保存并关闭」调用）。</summary>
	internal static void Save(bool enabled, bool gen1CardArtEnabled, bool runicDomeIntentGraphEnabled)
	{
		lock (SyncRoot)
		{
			_enabled = enabled;
			_gen1CardArtEnabled = gen1CardArtEnabled;
			_runicDomeIntentGraphEnabled = runicDomeIntentGraphEnabled;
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
					Gen1CardArtEnabled = gen1CardArtEnabled,
					RunicDomeIntentGraphEnabled = runicDomeIntentGraphEnabled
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
		if (_enabled.HasValue && _gen1CardArtEnabled.HasValue && _runicDomeIntentGraphEnabled.HasValue)
		{
			return;
		}

		ConfigFile config = LoadConfig();
		_enabled = config.FireCurseEnabled;
		_gen1CardArtEnabled = config.Gen1CardArtEnabled;
		_runicDomeIntentGraphEnabled = config.RunicDomeIntentGraphEnabled;
	}

	private static ConfigFile LoadConfig()
	{
		ConfigFile defaults = new()
		{
			ConfigVersion = CurrentVersion,
			FireCurseEnabled = DefaultEnabled,
			Gen1CardArtEnabled = DefaultGen1CardArtEnabled,
			RunicDomeIntentGraphEnabled = DefaultRunicDomeIntentGraphEnabled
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

		[JsonPropertyName("runic_dome_intent_graph_enabled")]
		public bool RunicDomeIntentGraphEnabled { get; set; }
	}
}
