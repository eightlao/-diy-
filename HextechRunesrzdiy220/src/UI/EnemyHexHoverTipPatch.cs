namespace HextechRunesrzdiy220;

/// <summary>
/// 本包敌方海克斯的悬浮提示：只显示主描述（标题 + enemyDescription + 图标）。
/// </summary>
/// <remarks>
/// 本体 GetEnemyHexHoverTips 会先 eager 地把「该海克斯的能力」也做成 HoverTip（HoverTipFactory.FromPower → GetDumbHoverTip）。
/// 本包的 EnemyHexPower 只是内部效果载体（IsVisibleInternal=false），没有 powers 表的 title/description，
/// 那份 LocException 会在方法返回之前抛出 —— 原先的 postfix「结果 Take(1)」根本轮不到执行，整个悬浮提示直接失败。
/// 改为 prefix：本包的敌方海克斯直接自己拼出主描述（不碰能力提示），其它（本体）敌方海克斯仍走原版。
/// 原版 GetEnemyHexHoverIcon 还会为一个本包并不存在的 res://HextechRunesrzdiy220/images/relics/rzdiyHexNNNEnemyRune.png
/// 打「Texture load miss」告警；这里直接用展示遗物自身的 Icon（PackedIconPath 已指向本体图标），不再触发。
/// </remarks>
[HarmonyPatch]
[PackPatch("ui.enemy-hex.hover-tips", "敌方海克斯的悬浮提示", Optional = true)]
internal static class EnemyHexHoverTipPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.GetEnemyHexHoverTips;

	[HarmonyPrefix]
	private static bool Prefix(object[] __args, ref IEnumerable<IHoverTip> __result)
	{
		int kind = Convert.ToInt32(__args[0]);
		if (!EnemyHexState.IsPackEnemyHex(kind))
		{
			return true;
		}

		try
		{
			if (HextechInternals.GetEnemyHexIconRelic is not { } getRelic
				|| HextechInternals.GetEnemyHexDescriptionFormatted is not { } getDescription
				|| getRelic.Invoke(null, [__args[0]]) is not RelicModel relic)
			{
				return true;
			}

			string description = getDescription.Invoke(null, [__args[0]]) as string ?? string.Empty;
			__result = [new HoverTip(relic.Title, description, relic.Icon)];
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn("EnemyHexHoverTip", $"main tip fallback failed: kind={kind} {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}
