namespace HextechRunesrzdiy220;

/// <summary>
/// 敌方「炸弹人」气态炸弹在固定站位遭遇中的纯几何摆放规则。
/// 千足虫这类自定义场景遭遇的固定槽位全部占满时，旧逻辑在「最右敌人右侧」放不下会掉到锚点下方，
/// 容易落到手牌区/屏幕下缘而点不到；这里改为始终留在阵型同一行，优先右侧，其次左侧，两侧都不够时夹在屏内。
/// </summary>
internal static class BombLayoutRules
{
	internal const float NeighborGap = 18f;
	internal const float ScreenEdgeGap = 8f;

	/// <summary>敌人节点的碰撞/视觉包围盒锚点（以节点 GlobalPosition 为中心，宽度取 Visuals.Bounds.Size.X）。</summary>
	internal readonly record struct EnemyFootprint(float CenterX, float CenterY, float Width);

	/// <summary>
	/// 在阵型同一行给炸弹选一个可点击的屏幕内位置。
	/// 1) 最右敌人右侧放得下 → 放右侧；2) 否则最左敌人左侧放得下 → 放左侧；
	/// 3) 两侧都放不下 → 同排夹到屏幕边缘，绝不掉到下一行（避免被手牌/屏幕下缘挡住）。
	/// </summary>
	internal static (float X, float Y) ChooseBesideFormation(
		float screenWidth,
		float bombWidth,
		EnemyFootprint leftmost,
		EnemyFootprint rightmost)
	{
		float width = Math.Max(0f, bombWidth);
		float halfBomb = width * 0.5f;
		float minX = halfBomb + ScreenEdgeGap;
		float maxX = screenWidth - halfBomb - ScreenEdgeGap;
		if (maxX < minX)
		{
			return (screenWidth * 0.5f, rightmost.CenterY);
		}

		float rightX = rightmost.CenterX + (Math.Max(0f, rightmost.Width) + width) * 0.5f + NeighborGap;
		if (rightX <= maxX)
		{
			return (Math.Max(minX, rightX), rightmost.CenterY);
		}

		float leftX = leftmost.CenterX - (Math.Max(0f, leftmost.Width) + width) * 0.5f - NeighborGap;
		if (leftX >= minX)
		{
			return (Math.Min(maxX, leftX), leftmost.CenterY);
		}

		float rightRoom = maxX - rightmost.CenterX;
		float leftRoom = leftmost.CenterX - minX;
		return rightRoom >= leftRoom
			? (maxX, rightmost.CenterY)
			: (minX, leftmost.CenterY);
	}
}
