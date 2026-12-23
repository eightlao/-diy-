namespace HextechRunesrzdiy180;

/// <summary>010 死亡证明的反射桥：走 HextechRunes 内部选择协调器的真实棱彩选择界面（无限刷新 = 自选全池）。</summary>
internal static class RzdiyHex010SelectionBridge
{
	// HextechRuneConfiguration.InfiniteRerollLimit == -1（internal const；该值在 0.115.0 的 HextechRunes 中固定）。
	private const int InfiniteRerollLimit = -1;

	internal sealed record RzdiyHex010RarityPage(HextechRarityTier Rarity, string Label, List<RelicModel> Options);

	internal static List<RelicModel>? BuildRarityPool(Player owner, RunState runState, HextechRarityTier rarity)
	{
		try
		{
			Assembly assembly = typeof(HextechRunesApi).Assembly;
			Type? builder = assembly.GetType("HextechRunes.HextechRunePoolBuilder");
			MethodInfo? build = builder?.GetMethod("BuildSelectableRunePool", BindingFlags.Public | BindingFlags.Static);
			MethodInfo? makeOption = builder?.GetMethod("CreateSelectableRuneOption", BindingFlags.Public | BindingFlags.Static);
			if (build == null || makeOption == null)
			{
				return null;
			}

			object? built = build.Invoke(null, new object?[] { owner, rarity, runState, null });
			if (built is not IEnumerable<RelicModel> relics)
			{
				return null;
			}

			List<RelicModel> options = [];
			foreach (RelicModel relic in relics)
			{
				if (makeOption.Invoke(null, new object?[] { owner, relic }) is RelicModel option)
				{
					options.Add(option);
				}
			}

			return options;
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"BuildRarityPool failed for {rarity}: {ex.GetType().Name}: {ex.Message}");
			return null;
		}
	}

	internal static List<RzdiyHex010RarityPage> BuildRarityPages(Player owner, RunState runState)
	{
		// 死亡证明新效果：移除自身，从「本局游戏解锁」的棱彩/黄金/白银三页里挑 1 个海克斯并获得。
		// 三页都用官方 BuildSelectableRunePool 的同一合法性口径（配置启用、版本可用、本幕允许、角色可用、已拥有与互斥排除）。
		List<RzdiyHex010RarityPage> pages = [];
		foreach ((HextechRarityTier rarity, string label) in new[] { (HextechRarityTier.Prismatic, "棱彩"), (HextechRarityTier.Gold, "黄金"), (HextechRarityTier.Silver, "白银") })
		{
			List<RelicModel>? options = BuildRarityPool(owner, runState, rarity);
			if (options is { Count: > 0 })
			{
				pages.Add(new RzdiyHex010RarityPage(rarity, label, options));
			}
		}
		return pages;
	}

	private const int SyncedChoiceBucketCapacity = 64;

	internal static async Task<RelicModel?> SelectPrismaticRuneAsync(Player owner, RunState runState, List<RelicModel> options, IReadOnlyList<RzdiyHex010RarityPage> pages)
	{
		// 与锻造选择同一套联机同步事务（本地弹界面，远端等同一候选下标还原）。
		Type? choiceType = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechSyncedRelicChoice");
		FieldInfo? kindField = choiceType?.GetField("RelicOption", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo? selectAsync = choiceType?.GetMethod("SelectAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (choiceType == null || kindField == null || selectAsync == null)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", "Synced prismatic selection API unavailable; using local selection.");
			return await OpenLocalPrismaticSelectionAsync(owner, runState, options, pages);
		}

		try
		{
			object kind = kindField.GetValue(null)!;
			if (options.Count <= SyncedChoiceBucketCapacity)
			{
				return await InvokeSyncedPrismaticSelectionAsync(
					selectAsync, kind, owner, options, "rzdiy-010-prismatic",
					() => OpenLocalPrismaticSelectionAsync(owner, runState, options, pages));
			}

			return await SelectBoundedMultiplayerPrismaticAsync(selectAsync, kind, owner, runState, options, pages);
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"Synced prismatic selection failed: {ex.GetType().Name}: {ex.Message}");
			throw;
		}
	}

	private static async Task<RelicModel?> InvokeSyncedPrismaticSelectionAsync(
		MethodInfo selectAsync, object kind, Player owner, IReadOnlyList<RelicModel> options, string context, Func<Task<RelicModel?>> selectLocal)
	{
		object? result = selectAsync.Invoke(null, new object?[] { kind, owner, options, context, true, selectLocal });
		if (result is Task<RelicModel?> task)
		{
			return await task;
		}

		if (result is Task plain)
		{
			await plain;
		}

		return null;
	}

	/// <summary>
	/// round140：HextechStableModelIdListCodec 单次候选上限 64，大于 64 的全池直接塞进
	/// HextechSyncedRelicChoice.SelectAsync 会在 CreateRelicChoice 抛 ArgumentOutOfRangeException（309）。
	/// 这里把大池拆成「分组代表 ≤64 → 组内 ≤64」两次官方同步选择：本机仍只在完整三页池界面选一次，
	/// 远端每次只收 ≤64 个候选 ID，最终按组内下标还原同一枚。未改官方线格式。
	/// </summary>
	private static async Task<RelicModel?> SelectBoundedMultiplayerPrismaticAsync(
		MethodInfo selectAsync, object kind, Player owner, RunState runState, List<RelicModel> options, IReadOnlyList<RzdiyHex010RarityPage> pages)
	{
		if (options.Count > SyncedChoiceBucketCapacity * SyncedChoiceBucketCapacity)
		{
			throw new InvalidOperationException($"Three-page prismatic pool too large for two-level sync: {options.Count}");
		}

		int groupSize = (options.Count + SyncedChoiceBucketCapacity - 1) / SyncedChoiceBucketCapacity;
		List<RelicModel> groupReps = [];
		for (int i = 0; i < options.Count; i += groupSize) groupReps.Add(options[i]);

		RelicModel? localChoice = null;
		RelicModel? groupRep = await InvokeSyncedPrismaticSelectionAsync(
			selectAsync, kind, owner, groupReps, "rzdiy-010-prismatic#stage1-groups",
			async () =>
			{
				localChoice = await OpenLocalPrismaticSelectionAsync(owner, runState, options, pages);
				if (localChoice == null) return null;
				int chosenIndex = IndexOfRelicOption(options, localChoice);
				if (chosenIndex < 0)
				{
					HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"Selected relic not found in three-page pool: {localChoice.Id.Entry}");
					return null;
				}
				return groupReps[chosenIndex / groupSize];
			});
		if (groupRep == null) return null;

		int group = IndexOfRelicOption(groupReps, groupRep);
		if (group < 0)
		{
			throw new InvalidOperationException("Synced three-page group representative is not in local option list.");
		}
		int start = group * groupSize;
		int count = Math.Min(groupSize, options.Count - start);
		List<RelicModel> groupOptions = options.GetRange(start, count);
		HextechRunesrzdiy180.PackLog.Info("RzdiyHex010", $"Bucket sync: options={options.Count} groupSize={groupSize} groups={groupReps.Count} chosenGroup={group} groupOptions={count}");

		return await InvokeSyncedPrismaticSelectionAsync(
			selectAsync, kind, owner, groupOptions, $"rzdiy-010-prismatic#stage2-{group}",
			() => Task.FromResult(localChoice));
	}

	private static int IndexOfRelicOption(IReadOnlyList<RelicModel> options, RelicModel? relic)
	{
		if (relic == null) return -1;
		for (int i = 0; i < options.Count; i++)
		{
			if (ReferenceEquals(options[i], relic)) return i;
		}

		var id = relic.CanonicalInstance?.Id ?? relic.Id;
		for (int i = 0; i < options.Count; i++)
		{
			if ((options[i].CanonicalInstance?.Id ?? options[i].Id) == id) return i;
		}
		return -1;
	}

	private static async Task<RelicModel?> OpenLocalPrismaticSelectionAsync(Player owner, RunState runState, List<RelicModel> options, IReadOnlyList<RzdiyHex010RarityPage> pages)
	{
		int initialCount = Math.Min(3, options.Count);
		List<RelicModel> initial = HextechStableRandom.PickDistinct(
			options,
			initialCount,
			runState,
			static relic => relic.Id.Entry,
			"rzdiy-010-prismatic-initial",
			HextechStableRandom.PlayerKey(owner));
		object? screen = await CreateSelectionScreenAsync(initial, options);
		if (screen == null)
		{
			return null;
		}

		AttachRarityTabs(screen, pages);

		MethodInfo? selectedMethod = screen.GetType().GetMethod("RelicsSelected", BindingFlags.Public | BindingFlags.Instance);
		if (selectedMethod == null)
		{
			return null;
		}

		object? selectedTask = selectedMethod.Invoke(screen, new object[] { true });
		if (selectedTask is Task<IEnumerable<RelicModel>> task)
		{
			IEnumerable<RelicModel> selected = await task;
			return selected.FirstOrDefault();
		}

		return null;
	}


	/// <summary>给官方自选界面加「棱彩 / 黄金 / 白银」三页标签：用按钮可见性切页，不改变官方确认/联机逻辑。</summary>
	private static void AttachRarityTabs(object screen, IReadOnlyList<RzdiyHex010RarityPage> pages)
	{
		try
		{
			if (screen is not Godot.Control control || pages.Count <= 1) return;
			if (control.FindChild("SelfPickPanel", true, false) is not Godot.Control panel) return;
			if (control.FindChild("SelfPickGrid", true, false) is not Godot.Control grid) return;
			HideDeathProofChrome(control, panel);

			Dictionary<string, int> pageByEntry = new(StringComparer.Ordinal);
			for (int i = 0; i < pages.Count; i++)
			{
				foreach (RelicModel option in pages[i].Options) pageByEntry[ModelDb.GetId(option.GetType()).Entry] = i;
			}

			List<Godot.Button>[] pageButtons = new List<Godot.Button>[pages.Count];
			for (int i = 0; i < pages.Count; i++) pageButtons[i] = [];
			foreach (Godot.Node child in grid.GetChildren())
			{
				if (child is not Godot.Button button) continue;
				string name = button.Name.ToString();
				const string prefix = "SelfPick_";
				if (!name.StartsWith(prefix, StringComparison.Ordinal)) continue;
				int pageIndex = pageByEntry.TryGetValue(name[prefix.Length..], out int page) ? page : 0;
				pageButtons[pageIndex].Add(button);
			}

			Godot.HBoxContainer tabs = new()
			{
				Name = "RzdiyHex010RarityTabs",
				SizeFlagsHorizontal = Godot.Control.SizeFlags.ExpandFill,
				Alignment = Godot.BoxContainer.AlignmentMode.Center
			};
			tabs.AddThemeConstantOverride("separation", 12);
			List<Godot.Button> tabButtons = [];
			void ShowPage(int pageIndex)
			{
				for (int i = 0; i < pageButtons.Length; i++)
				{
					foreach (Godot.Button button in pageButtons[i]) button.Visible = i == pageIndex;
				}
				for (int i = 0; i < tabButtons.Count; i++) tabButtons[i].ButtonPressed = i == pageIndex;
			}
			for (int i = 0; i < pages.Count; i++)
			{
				int pageIndex = i;
				Godot.Button tab = new()
				{
					Name = $"Rzdiy010RarityTab_{i}",
					Text = pages[i].Label,
					ToggleMode = true,
					ButtonPressed = i == 0,
					CustomMinimumSize = new Godot.Vector2(170f, 52f)
				};
				tab.Pressed += () => ShowPage(pageIndex);
				tabs.AddChild(tab);
				tabButtons.Add(tab);
			}
			panel.AddChild(tabs);
			panel.MoveChild(tabs, 1);
			ShowPage(0);
			HextechRunesrzdiy180.PackLog.Info("RzdiyHex010", $"Rarity pages attached: {string.Join("/", pages.Select(static p => $"{p.Label}={p.Options.Count}"))}");
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"AttachRarityTabs failed: {ex.GetType().Name}: {ex.Message}");
		}
	}


	/// <summary>死亡证明专属：去掉官方选择页的标题「选择一枚海克斯符文」和无限重随说明，并把空确认文案改为「选择一个海克斯」。</summary>
	private static void HideDeathProofChrome(Godot.Control control, Godot.Control panel)
	{
		// Title = ContentPanel/MarginContainer/root 的第一个子节点（BuildContentRoot 顺序固定）。
		if (control.FindChild("ContentPanel", true, false) is Godot.Control contentPanel
			&& contentPanel.GetChildCount() > 0
			&& contentPanel.GetChild(0) is Godot.Control contentMargin
			&& contentMargin.GetChildCount() > 0
			&& contentMargin.GetChild(0) is Godot.Control root
			&& root.GetChildCount() > 0
			&& root.GetChild(0) is Godot.Control title)
		{
			title.Visible = false;
		}

		// SelfPickPanel 原顺序：hint(MegaLabel) → ScrollContainer → ConfirmButton。
		if (panel.GetChildCount() > 0 && panel.GetChild(0) is Godot.Control hint && hint is not Godot.ScrollContainer)
		{
			hint.Visible = false;
		}

		try
		{
			FieldInfo? confirmLabelField = control.GetType().GetField("_selfPickConfirmLabel", BindingFlags.Instance | BindingFlags.NonPublic);
			object? confirmLabel = confirmLabelField?.GetValue(control);
			if (confirmLabel != null)
			{
				MethodInfo? setText = confirmLabel.GetType().GetMethod("SetTextAutoSize", [typeof(string)]);
				if (setText != null) setText.Invoke(confirmLabel, ["选择一个海克斯"]);
				else confirmLabel.GetType().GetProperty("Text")?.SetValue(confirmLabel, "选择一个海克斯");
			}
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"Adjust handle chrome failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static async Task<object?> CreateSelectionScreenAsync(IReadOnlyList<RelicModel> initial, IReadOnlyList<RelicModel> selfPickPool)
	{
		Type? coordinator = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechRuneSelectionCoordinator");
		MethodInfo? create = coordinator?.GetMethod("CreateRuneSelectionScreenAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (create == null)
		{
			return null;
		}

		ParameterInfo[] parameters = create.GetParameters();
		object?[] args = new object?[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
		}

		void SetByName(string name, object? value)
		{
			for (int i = 0; i < parameters.Length; i++)
			{
				if (parameters[i].Name == name)
				{
					args[i] = value;
					return;
				}
			}
		}

		SetByName("relics", initial);
		SetByName("monsterHexRelic", null);
		SetByName("playerRuneRerollLimit", InfiniteRerollLimit);
		SetByName("selfPickPool", selfPickPool);
		SetByName("continueOnly", false);

		object? taskObject = create.Invoke(null, args);
		if (taskObject is Task task)
		{
			await task;
			return task.GetType().GetProperty("Result")?.GetValue(task);
		}

		return null;
	}
}
