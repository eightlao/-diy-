using System.Runtime.CompilerServices;
using Godot;

namespace HextechRunesrzdiy220;

/// <summary>
/// 在 HextechRunes 本体配置菜单的「杂项」页追加「是否启用火堆诅咒」开关，沿用本菜单的保存、取消与重置语义。
/// </summary>
/// <remarks>
/// <para>本体配置菜单是 HextechRunes 的 internal/private 代码，这里不改本体源码，只用 Harmony + 反射接入：</para>
/// <list type="bullet">
/// <item>后缀 <c>CreateMiscUiSection</c>：调用本体私有的 <c>CreateBooleanOption</c>，把开关追加到杂项卡片现有开关组末尾；
/// 外观、整行点击、手柄焦点圈与 <c>BooleanBindings</c> 登记都沿用本体实现；标题固定为「是否启用火堆诅咒」，说明传空串。</item>
/// <item>前缀 <c>ResetPage</c>：当前页为「杂项」时先把本开关的待保存值改回默认关闭；原方法随后调用
/// <c>UpdateBooleanToggles(context.BooleanBindings)</c>，会按绑定把按下态与旋钮位置一并刷新。</item>
/// <item>后缀 <c>SaveAndClose</c>：与本体保存同一时刻把待保存值交给 <see cref="FireCurseSettings.Save"/> 落盘。</item>
/// </list>
/// <para>待保存值只放在以菜单会话（私有 ConfigMenuContext）为键的弱表里：每次打开菜单都是新会话，从
/// <see cref="FireCurseSettings.Enabled"/> 初始化；「取消」与 Esc 走本体 <c>CloseWithoutSaving</c>，不调用
/// <c>SaveAndClose</c>，会话随覆盖层销毁后值被丢弃，既不写盘也不改已保存值。本开关不进入运行配置快照与分享码，
/// 也不改任何禁用集合。</para>
/// <para>缺少目标方法或控件构造器时（本体改版等），补丁按 Optional 跳过且不添加开关，菜单其余内容照常工作；
/// 缺失的成员会由 <see cref="PackReflection"/> 登记进启动摘要。</para>
/// <para>按扩展包校验约定，三个注入点各用一个唯一的 [PackPatch] 编号：主注入点为 ui.fire-curse.config-toggle，
/// 重置与落盘分别为 ui.fire-curse.config-toggle.reset / ui.fire-curse.config-toggle.save。</para>
/// </remarks>
internal static class FireCurseConfigToggle
{
	/// <summary>开关在杂项页显示的标题（必须与需求文案逐字一致，不加引号或前后缀）。</summary>
	internal const string ToggleTitle = "是否启用火堆诅咒";

	private const string LogTag = "FireCurse";
	private const string HooksTypeName = "HextechRunes.HextechRuneConfigMenuHooks";
	private const string DetailsPageName = "Details";

	/// <summary>一次配置菜单会话里的待保存值；只有点「保存并关闭」才写盘。</summary>
	private sealed class ToggleState
	{
		internal bool Value;

		/// <summary>本开关的 Pill 按钮；仅在选中页属性取不到时用于可见性兜底判断。</summary>
		internal BaseButton? Toggle;
	}

	// 以 ConfigMenuContext 的引用为键（ConditionalWeakTable 不调用 record 的 Equals），每次打开菜单互不干扰。
	private static readonly ConditionalWeakTable<object, ToggleState> States = new();

	private static readonly MenuBinding? Bound = MenuBinding.TryCreate();

	/// <summary>从本体配置菜单反射出的入口；任一必需成员缺失时整体为 null（开关不出现，菜单其余部分照常）。</summary>
	private sealed record MenuBinding(
		MethodInfo CreateMiscUiSection,
		MethodInfo CreateBooleanOption,
		MethodInfo ResetPage,
		MethodInfo SaveAndClose,
		PropertyInfo? SelectedPage)
	{
		internal static MenuBinding? TryCreate()
		{
			try
			{
				Type? hooks = typeof(HextechRunesApi).Assembly.GetType(HooksTypeName, throwOnError: false);
				if (hooks == null)
				{
					PackReflection.ReportMissing(HooksTypeName);
					return null;
				}

				MethodInfo? createMiscUiSection = FindUnique(hooks, "CreateMiscUiSection", static method =>
					method.GetParameters().Length == 1 && typeof(Control).IsAssignableFrom(method.ReturnType));
				if (createMiscUiSection == null)
				{
					PackReflection.ReportMissing($"{HooksTypeName}.CreateMiscUiSection(ConfigMenuContext)");
					return null;
				}

				Type contextType = createMiscUiSection.GetParameters()[0].ParameterType;
				MethodInfo? createBooleanOption = FindUnique(hooks, "CreateBooleanOption", method =>
				{
					ParameterInfo[] parameters = method.GetParameters();
					return parameters.Length == 5
						&& parameters[0].ParameterType == contextType
						&& parameters[1].ParameterType == typeof(string)
						&& parameters[2].ParameterType == typeof(string)
						&& parameters[3].ParameterType == typeof(Func<bool>)
						&& parameters[4].ParameterType == typeof(Action<bool>)
						&& typeof(Control).IsAssignableFrom(method.ReturnType);
				});
				MethodInfo? resetPage = FindUnique(hooks, "ResetPage", method =>
					method.ReturnType == typeof(void) && HasSingleParameter(method, contextType));
				MethodInfo? saveAndClose = FindUnique(hooks, "SaveAndClose", method =>
					method.ReturnType == typeof(void) && HasSingleParameter(method, contextType));

				bool complete = true;
				if (createBooleanOption == null)
				{
					PackReflection.ReportMissing($"{HooksTypeName}.CreateBooleanOption(ConfigMenuContext, String, String, Func<bool>, Action<bool>)");
					complete = false;
				}

				if (resetPage == null)
				{
					PackReflection.ReportMissing($"{HooksTypeName}.ResetPage(ConfigMenuContext)");
					complete = false;
				}

				if (saveAndClose == null)
				{
					PackReflection.ReportMissing($"{HooksTypeName}.SaveAndClose(ConfigMenuContext)");
					complete = false;
				}

				if (!complete)
				{
					return null;
				}

				// 选中页只用于判断「重置当前页」是否落在杂项页；缺失时退回开关可见性判断，不阻断开关本身。
				PropertyInfo? selectedPage = contextType.GetProperty("SelectedPage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				return new MenuBinding(createMiscUiSection, createBooleanOption!, resetPage!, saveAndClose!, selectedPage);
			}
			catch (Exception ex)
			{
				PackReflection.ReportMissing($"{HooksTypeName} (reflection failed: {ex.GetType().Name}: {ex.Message})");
				return null;
			}
		}
	}

	/// <summary>杂项卡片建好后追加开关；<paramref name="context"/> 是本次菜单会话（本体私有 ConfigMenuContext）。</summary>
	private static void OnSectionCreated(object? context, Control? card)
	{
		try
		{
			MenuBinding? binding = Bound;
			if (binding == null || context is null || card == null)
			{
				return;
			}

			if (States.TryGetValue(context, out _))
			{
				return;
			}

			VBoxContainer? section = FindFirst<VBoxContainer>(card);
			if (section == null)
			{
				PackLog.Warn(LogTag, "misc section layout not recognized; fire curse toggle was not added.");
				return;
			}

			ToggleState state = new() { Value = FireCurseSettings.Enabled };
			Func<bool> getValue = () => state.Value;
			Action<bool> setValue = value => state.Value = value;
			object? created = binding.CreateBooleanOption.Invoke(null, [context, ToggleTitle, string.Empty, getValue, setValue]);
			if (created is not Control row)
			{
				PackLog.Warn(LogTag, "CreateBooleanOption returned no row; fire curse toggle was not added.");
				return;
			}

			state.Toggle = FindFirst<BaseButton>(row);
			States.Add(context, state);
			section.AddChild(row);
		}
		catch (Exception ex)
		{
			Exception cause = ex is TargetInvocationException { InnerException: { } inner } ? inner : ex;
			PackLog.Warn(LogTag, $"fire curse toggle injection failed: {cause.GetType().Name}: {cause.Message}");
		}
	}

	/// <summary>「重置当前页」前缀：只在杂项页把待保存值回默认关闭，随后原方法会按绑定刷新开关视觉。</summary>
	private static void ResetPendingIfOnDetailsPage(object? context)
	{
		try
		{
			MenuBinding? binding = Bound;
			if (binding == null || context is null || !States.TryGetValue(context, out ToggleState? state) || state is null)
			{
				return;
			}

			if (!IsDetailsPage(binding, context, state))
			{
				return;
			}

			state.Value = FireCurseSettings.DefaultEnabled;
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"fire curse reset failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static bool IsDetailsPage(MenuBinding binding, object context, ToggleState state)
	{
		string? pageName = binding.SelectedPage?.GetValue(context)?.ToString();
		if (string.Equals(pageName, DetailsPageName, StringComparison.Ordinal))
		{
			return true;
		}

		if (pageName is "Counts" or "RunePools" or "Forges")
		{
			return false;
		}

		// 页枚举改名或 SelectedPage 缺失时退回可见性判断：只有当前选中的页签节点可见。
		return state.Toggle is { } toggle && GodotObject.IsInstanceValid(toggle) && toggle.IsVisibleInTree();
	}

	/// <summary>「保存并关闭」后缀：与本体保存同一时刻落盘；取消/关闭覆盖层不经过这里。</summary>
	private static void SavePending(object? context)
	{
		try
		{
			if (context is null || !States.TryGetValue(context, out ToggleState? state) || state is null)
			{
				return;
			}

			FireCurseSettings.Save(state.Value);
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"fire curse save failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static MethodInfo? FindUnique(Type type, string name, Func<MethodInfo, bool> predicate)
	{
		MethodInfo[] matches = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			.Where(method => method.Name == name && predicate(method))
			.ToArray();
		return matches.Length == 1 ? matches[0] : null;
	}

	private static bool HasSingleParameter(MethodInfo method, Type parameterType)
	{
		ParameterInfo[] parameters = method.GetParameters();
		return parameters.Length == 1 && parameters[0].ParameterType == parameterType;
	}

	private static TNode? FindFirst<TNode>(Node node)
		where TNode : Node
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is TNode match)
			{
				return match;
			}

			if (FindFirst<TNode>(child) is { } nested)
			{
				return nested;
			}
		}

		return null;
	}

	// 只在创建杂项卡片时追加开关；其它页签不会走到这里。
	[HarmonyPatch]
	[PackPatch("ui.fire-curse.config-toggle", "火堆诅咒开关", Optional = true)]
	private static class MiscUiSectionPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? Target() => Bound?.CreateMiscUiSection;

		// ConfigMenuContext 是本体私有类型，只能按参数位置取（用 __args 不依赖该类型的可见性）；返回值是杂项卡片 PanelContainer。
		[HarmonyPostfix]
		private static void Postfix(object[] __args, Control __result)
		{
			OnSectionCreated(__args.Length > 0 ? __args[0] : null, __result);
		}
	}

	// 「重置当前页」：只在杂项页回默认；前缀先改待保存值，原方法的 UpdateBooleanToggles 随即刷新视觉。
	// validate_content.py 要求 [PackPatch] 编号全局唯一，三个注入点各用一个编号；主注入点仍为约定的 ui.fire-curse.config-toggle。
	[HarmonyPatch]
	[PackPatch("ui.fire-curse.config-toggle.reset", "火堆诅咒开关：重置", Optional = true)]
	private static class ResetPagePatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? Target() => Bound?.ResetPage;

		[HarmonyPrefix]
		private static void Prefix(object[] __args)
		{
			ResetPendingIfOnDetailsPage(__args.Length > 0 ? __args[0] : null);
		}
	}

	// 「保存并关闭」：只有本体保存流程走到这里才落盘；取消/Esc 走 CloseWithoutSaving，不会调用本方法。
	[HarmonyPatch]
	[PackPatch("ui.fire-curse.config-toggle.save", "火堆诅咒开关：保存", Optional = true)]
	private static class SaveAndClosePatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? Target() => Bound?.SaveAndClose;

		[HarmonyPostfix]
		private static void Postfix(object[] __args)
		{
			SavePending(__args.Length > 0 ? __args[0] : null);
		}
	}
}
