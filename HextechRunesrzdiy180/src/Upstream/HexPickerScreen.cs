using Godot;
using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy180;

/// <summary>「死亡证明」的自选界面：在本体的自选面板上按稀有度分页，从本局能选到的全部海克斯里选一个。</summary>
internal static class HexPickerScreen
{
	private const string LogTag = "HexPicker";
	private const string IconButtonPrefix = "SelfPick_";

	// 本体一次同步选择最多传 64 个候选。
	private const int MaxSyncedOptions = 64;

	internal sealed record Page(HextechRarityTier Rarity, IReadOnlyList<RelicModel> Options);

	/// <summary>棱彩、黄金、白银各一页，没有候选的稀有度不出现。候选与正常选海克斯时的条件相同。</summary>
	internal static List<Page> BuildPages(Player owner)
	{
		if (HextechInternals.BuildSelectableRunePool is not { } buildPool || HextechInternals.CreateSelectableRuneOption is not { } createOption)
		{
			return [];
		}

		HextechRarityTier[] rarities = [HextechRarityTier.Prismatic, HextechRarityTier.Gold, HextechRarityTier.Silver];
		return rarities
			.Select(rarity => new Page(rarity, buildPool(owner, rarity, (RunState)owner.RunState, null).Select(relic => createOption(owner, relic)).ToList()))
			.Where(static page => page.Options.Count > 0)
			.ToList();
	}

	/// <summary>让玩家选一个。联机时由选择者本机打开界面，其他端等待同步结果。</summary>
	/// <remarks>
	/// 候选超过一次能同步的数量时分两次传：先传选中的是哪一组，再传组内第几个。玩家只在界面上选一次。
	/// </remarks>
	internal static async Task<RelicModel?> PickAsync(Player owner, IReadOnlyList<Page> pages)
	{
		List<RelicModel> options = pages.SelectMany(static page => page.Options).ToList();
		if (options.Count <= MaxSyncedOptions)
		{
			return await SyncAsync(owner, options, "rzdiy-010-prismatic", () => PickLocallyAsync(owner, options, pages));
		}

		int groupSize = (options.Count + MaxSyncedOptions - 1) / MaxSyncedOptions;
		List<RelicModel[]> groups = options.Chunk(groupSize).ToList();
		List<RelicModel> representatives = groups.Select(static group => group[0]).ToList();
		RelicModel? picked = null;
		RelicModel? representative = await SyncAsync(owner, representatives, "rzdiy-010-prismatic#stage1-groups", async () =>
		{
			picked = await PickLocallyAsync(owner, options, pages);
			int index = IndexOf(options, picked);
			return index < 0 ? null : representatives[index / groupSize];
		});
		int groupIndex = IndexOf(representatives, representative);
		return groupIndex < 0
			? null
			: await SyncAsync(owner, groups[groupIndex], $"rzdiy-010-prismatic#stage2-{groupIndex}", () => Task.FromResult(picked));
	}

	private static async Task<RelicModel?> SyncAsync(Player owner, IReadOnlyList<RelicModel> options, string context, Func<Task<RelicModel?>> pickLocally)
	{
		if (HextechInternals.SelectSyncedRelicAsync(owner, options, context, pickLocally) is { } synced)
		{
			return await synced;
		}

		if (HextechRelicBase.IsNetworkMultiplayerRun())
		{
			PackLog.Error(LogTag, "Synchronized selection is unavailable with this HextechRunes build; nothing was selected.");
			return null;
		}

		return await pickLocally();
	}

	private static int IndexOf(IReadOnlyList<RelicModel> options, RelicModel? relic)
	{
		for (int i = 0; relic != null && i < options.Count; i++)
		{
			if (options[i].Id == relic.Id)
			{
				return i;
			}
		}

		return -1;
	}

	private static async Task<RelicModel?> PickLocallyAsync(Player owner, IReadOnlyList<RelicModel> options, IReadOnlyList<Page> pages)
	{
		// 界面要求先给出一组初始选项；自选模式下不会显示。
		List<RelicModel> initial = HextechStableRandom.PickDistinct(
			options,
			3,
			(RunState)owner.RunState,
			static relic => relic.Id.Entry,
			"rzdiy-010-prismatic-initial",
			HextechStableRandom.PlayerKey(owner));
		if (await HextechInternals.OpenSelfPickScreenAsync(initial, options) is not { } screen)
		{
			return null;
		}

		try
		{
			Customize(screen, pages);
		}
		catch (Exception ex)
		{
			// 只影响外观，本体的自选界面本身仍然可用。
			PackLog.Warn(LogTag, $"Could not customize the selection screen: {ex.GetType().Name}: {ex.Message}");
		}

		return (await HextechInternals.AwaitSelectedRelicsAsync(screen)).FirstOrDefault();
	}

	private static void Customize(Control screen, IReadOnlyList<Page> pages)
	{
		if (screen.FindChild("SelfPickPanel", recursive: true, owned: false) is not Control panel
			|| screen.FindChild("SelfPickGrid", recursive: true, owned: false) is not Control grid)
		{
			return;
		}

		HideHeader(panel);
		HextechInternals.GetSelfPickConfirmLabel(screen)?.SetTextAutoSize(new LocString("card_selection", "RZDIY_PICK_ONE_HEX").GetFormattedText());
		if (pages.Count > 1)
		{
			AddRarityTabs(panel, grid, pages);
		}
	}

	// 本体的标题和说明写的是“选择一枚海克斯符文、可无限刷新”，与本海克斯不符。
	// 标题是内容区的第一个子节点，说明是自选面板的第一个子节点。
	private static void HideHeader(Control panel)
	{
		if (panel.GetParent()?.GetChildOrNull<Control>(0) is { } title && title != panel)
		{
			title.Visible = false;
		}

		if (panel.GetChildOrNull<Control>(0) is { } hint and not ScrollContainer)
		{
			hint.Visible = false;
		}
	}

	private static void AddRarityTabs(Control panel, Control grid, IReadOnlyList<Page> pages)
	{
		Dictionary<string, int> pageByEntry = pages
			.SelectMany(static (page, index) => page.Options.Select(option => (option.Id.Entry, index)))
			.ToDictionary(static option => option.Entry, static option => option.index, StringComparer.Ordinal);
		ILookup<int, Button> buttonsByPage = grid.GetChildren()
			.OfType<Button>()
			.Where(static button => button.Name.ToString().StartsWith(IconButtonPrefix, StringComparison.Ordinal))
			.ToLookup(button => pageByEntry.GetValueOrDefault(button.Name.ToString()[IconButtonPrefix.Length..]));

		HBoxContainer tabs = new()
		{
			Name = "HexPickerRarityTabs",
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			Alignment = BoxContainer.AlignmentMode.Center
		};
		tabs.AddThemeConstantOverride("separation", 12);
		for (int i = 0; i < pages.Count; i++)
		{
			int page = i;
			Button tab = new()
			{
				Text = new LocString("relic_collection", $"HEXTECH_SERIES.{pages[i].Rarity.ToString().ToUpperInvariant()}").GetFormattedText(),
				ToggleMode = true,
				CustomMinimumSize = new Vector2(170f, 52f)
			};
			tab.Pressed += () => ShowPage(page);
			tabs.AddChild(tab);
		}

		panel.AddChild(tabs);
		panel.MoveChild(tabs, 1);
		ShowPage(0);

		void ShowPage(int page)
		{
			for (int i = 0; i < pages.Count; i++)
			{
				tabs.GetChild<Button>(i).ButtonPressed = i == page;
				foreach (Button button in buttonsByPage[i])
				{
					button.Visible = i == page;
				}
			}
		}
	}
}
