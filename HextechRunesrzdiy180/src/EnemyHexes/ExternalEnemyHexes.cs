using System.Collections;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Monsters;

namespace HextechRunes;

/// <summary>外部敌方海克斯（公开 API RegisterEnemyHex）的 Power / 监测桥。
/// 展示遗物复用同名玩家海克斯（RareTreasureRune / GoldRichesRune / BombardierRune）；
/// 实际效果：RareTreasure 用 Hook.ShouldGenerateTreasure postfix；GoldRiches 用 PlayerCmd.GainGold prefix；
/// Bombardier 用施加到每个敌人身上的 PowerModel.AfterCurrentHpChanged。所有活动检测都经反射读本体的 HextechMayhemModifier。</summary>
internal static class PackEnemyHexState
{
	private static readonly Dictionary<Type, int> KindsByDisplayType = new();
	private static bool _loaded;

	internal static int? FindKind(Type displayRelicType)
	{
		try
		{
			Assembly baseAsm = typeof(HextechRelicBase).Assembly;
			Type? registryType = baseAsm.GetType("HextechRunes.HextechContentRegistry");
			object? metadata = registryType?.GetProperty("MonsterHexMetadata", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
			object? dictObj = metadata?.GetType().GetProperty("ExternalByKind")?.GetValue(metadata);
			if (dictObj is IDictionary dict)
			{
				foreach (DictionaryEntry entry in dict)
				{
					object? value = entry.Value;
					object? registration = value?.GetType().GetProperty("Registration")?.GetValue(value);
					if (registration?.GetType().GetProperty("DisplayRelicType")?.GetValue(registration) is Type type
						&& type == displayRelicType) return Convert.ToInt32(entry.Key);
				}
			}
		}
		catch (Exception ex) { HextechLog.Warn("EnemyHex", $"FindKind failed: {ex.GetType().Name}: {ex.Message}"); }
		return null;
	}

	internal static bool IsActive(IRunState? runState, Type displayRelicType)
	{
		if (runState == null) return false;
		try
		{
			int kind = FindKind(displayRelicType) ?? 0;
			if (kind == 0) return false;
			Type? modifierType = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechMayhemModifier");
			if (modifierType == null) return false;
			MethodInfo? findIn = modifierType.GetMethod("FindIn", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			object? modifier = findIn?.Invoke(null, [runState]);
			if (modifier == null) return false;
			object? active = modifierType.GetMethod("GetActiveMonsterHexes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(modifier, null);
			if (active is IEnumerable list)
			{
				foreach (object? value in list)
					if (Convert.ToInt32(value) == kind) return true;
			}
		}
		catch (Exception ex) { HextechLog.Warn("EnemyHex", $"IsActive failed: {ex.GetType().Name}: {ex.Message}"); }
		return false;
	}
}

/// <summary>金币灿灿（敌方）：外部敌方海克斯的占位 Power；实际扣金由 GoldRichesEnemyHexHook 的 Harmony prefix 做（含战斗外奖励）。</summary>
public sealed class GoldRichesEnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool IsVisibleInternal => false;
	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}

/// <summary>稀世珍宝（敌方）的占位 Power；实际“第 1/2/2 个宝箱为空”由 RareTreasureEnemyHexHook 的 Hook postfix 做。</summary>
public sealed class RareTreasureEnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool IsVisibleInternal => false;
	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}

/// <summary>炸弹人（敌方）：每名敌人按当前幕的“已损失生命百分比”阈值（50/25/15%，即 Amount）达到时召唤 1 个 GasBomb；每场战斗最多召唤 1 个。
/// 文本“每损失50%/25%/15%血量”→按已损失量判定（当前HP ≤ MaxHp×(100−Amount)%），不是剩余HP≤Amount%。
/// 2026-12-21：原实现只看 EncounterModel.GetNextSlot；绝大多数普通遭遇没有自定义 Slots（Slots 为空）→ 返回 "" → 永远不召唤。
/// 现在无空闲 slot 时用 null slot 召唤（CreatureCmd.Add 对无 slot 敌人完全合法），再按原版 PositionEnemies 重排全部敌人；
/// 若是有自定义场景的遭遇但 slot 已用尽，则把 bombs 放到最右敌人的右侧并避开屏幕边界（多个炸弹逐个算，不重叠）。</summary>
public sealed class BombardierEnemyPower : PowerModel
{
	private bool _triggered;

	private static readonly MethodInfo? AutoLayoutEnemiesMethod = typeof(NCombatRoom).GetMethod(
		"PositionEnemies", BindingFlags.Instance | BindingFlags.NonPublic);

	// 2026-12-22 round120：新增召唤后原版只 PositionEnemies、不会重算容器缩放；
	// 多怪+气态炸弹会把单排撑出屏幕（碰撞区打不到）。补调原版 _Ready 用的同一缩放算法。
	private static readonly MethodInfo? AdjustScaleForAspectRatioMethod = typeof(NCombatRoom).GetMethod(
		"AdjustCreatureScaleForAspectRatio", BindingFlags.Instance | BindingFlags.NonPublic);

	private const int MaxLiveGasBombs = 1;

	// 2026-12-22 round122（用户口径）：不能每场只1只，允许“同时1只、死后回合再召”。
	// 记录本海克斯召唤的 GasBomb 在召唤时被整体左移的距离（来自 AdjustCreatureScaleForAspectRatio），
	// 它死亡时把敌方容器右移回同样距离，反复召唤不累积漂移。仅登记本海克斯自己召的炸弹。
	private sealed class BombardierBombShift
	{
		public float LeftShift;
	}

	private static readonly ConditionalWeakTable<Creature, BombardierBombShift> GasBombLeftShifts = new();

	public override PowerType Type => PowerType.Debuff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool IsVisibleInternal => false;
	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (_triggered || delta >= 0m || creature != Owner || !creature.IsAlive || creature.MaxHp <= 0) return;
		if (creature.Monster is GasBomb) return;
		if (Amount <= 0) return;
		decimal lostHpPercent = (decimal)(creature.MaxHp - creature.CurrentHp) * 100m / creature.MaxHp;
		if (lostHpPercent < Amount) return;
		if (creature.CombatState is not HextechCombatState combatState) return;
		// 2026-12-22 round122：撤销 round121 的「每场1只」硬上限，回到「场上最多同时1只」。
		// 已有存活炸弹时本次跳过（_triggered 保持 false，等炸弹死亡后由之后的失血再召），
		// 这样多回合可反复出现；每次左移由 AfterDeath 的右移补偿抵消。
		if (combatState.Enemies.Any(static enemy => enemy.IsAlive && enemy.Monster is GasBomb))
		{
			HextechLog.Info("RzdiyBombardier", $"summon skipped: {MaxLiveGasBombs} live GasBomb cap reached (enemy {creature.CombatId}).");
			return;
		}
		_triggered = true;
		try
		{
			await SummonGasBombAsync(combatState);
		}
		catch (Exception ex)
		{
			HextechLog.Warn("RzdiyBombardier", $"GasBomb summon failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	// 2026-12-22 round122：仅对「本海克斯召唤并登记了左移量」的 GasBomb：它死亡时把敌方容器
	// 往右移回召唤时被 AdjustCreatureScaleForAspectRatio 左移的同一距离（仅平移，不重置缩放）。
	// 其它来源的 GasBomb/其它死亡不在 GasBombLeftShifts 里，完全不受影响。
	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (wasRemovalPrevented
			|| creature.Monster is not GasBomb
			|| !GasBombLeftShifts.TryGetValue(creature, out BombardierBombShift? shift))
		{
			return Task.CompletedTask;
		}

		GasBombLeftShifts.Remove(creature);
		if (shift.LeftShift <= 0.01f)
		{
			return Task.CompletedTask;
		}

		NCombatRoom? room = NCombatRoom.Instance;
		NCreature? node = room?.GetCreatureNodeIncludingDying(creature);
		if (room == null || node?.GetParent() is not Control enemyContainer)
		{
			return Task.CompletedTask;
		}

		enemyContainer.Position += new Vector2(shift.LeftShift, 0f);
		room.UpdateCreatureNavigation();
		HextechLog.Info("RzdiyBombardier", $"GasBomb died: enemy container shifted right by {shift.LeftShift:0.0}px (only own GasBomb).");
		return Task.CompletedTask;
	}

	private static async Task SummonGasBombAsync(ICombatState combatState)
	{
		string slot = combatState.Encounter?.GetNextSlot(combatState) ?? string.Empty;
		bool usedSlot = !string.IsNullOrEmpty(slot);
		Creature bomb = await CreatureCmd.Add<GasBomb>(combatState, usedSlot ? slot : null);
		HextechLog.Info("RzdiyBombardier", $"summoned GasBomb slot={(usedSlot ? slot : "<none>")} fallbackLayout={!usedSlot} enemies={combatState.Enemies.Count}.");
		if (!usedSlot)
		{
			try
			{
				RepairSummonedGasBombLayout(combatState, bomb);
			}
			catch (Exception ex)
			{
				HextechLog.Warn("RzdiyBombardier", $"GasBomb fallback layout failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 无 slot 的普通遭遇：复刻 NCombatRoom.CreateEnemyNodes 的 PositionEnemies 自动横向排布（包括全部敌人，
	// 它已处理 960 宽内居中、逐只宽度与间隔、过宽压缩）。有 slot 场景的遭遇但 slot 用尽：把新炸弹放到最右
	// 存活敌人的右侧，若越界则下一行，避免多个炸弹叠在同一坐标。
	private static void RepairSummonedGasBombLayout(ICombatState combatState, Creature bomb)
	{
		NCombatRoom? room = NCombatRoom.Instance;
		NCreature? bombNode = room?.GetCreatureNode(bomb);
		if (room == null || bombNode == null)
		{
			return;
		}

		if ((combatState.Encounter?.Slots.Count ?? 0) == 0 && AutoLayoutEnemiesMethod != null)
		{
			List<NCreature> nodes = room.CreatureNodes
				.Where(static node => node.Entity.Side == CombatSide.Enemy && node.Entity.IsAlive)
				.ToList();
			float scaling = combatState.Encounter?.GetCameraScaling() ?? 1f;
			float beforeX = (bombNode.GetParent() as Control)?.Position.X ?? 0f;
			AutoLayoutEnemiesMethod.Invoke(room, new object[] { nodes, scaling });
			// round120：原版只在 _Ready / 窗口尺寸改变时 AdjustCreatureScaleForAspectRatio；
			// 战斗中途加怪（气态炸弹）后必须补调，否则 960 基准宽度算出的排布越界、Hitbox 打不到。
			try
			{
				if (AdjustScaleForAspectRatioMethod != null)
				{
					AdjustScaleForAspectRatioMethod.Invoke(room, null);
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("RzdiyBombardier", $"AdjustCreatureScaleForAspectRatio failed: {ex.GetType().Name}: {ex.Message}");
			}
			float afterX = (bombNode.GetParent() as Control)?.Position.X ?? beforeX;
			float leftShift = beforeX - afterX;
			if (leftShift > 0.01f)
			{
				GasBombLeftShifts.Add(bomb, new BombardierBombShift { LeftShift = leftShift });
				HextechLog.Info("RzdiyBombardier", $"GasBomb summoned: recorded left shift {leftShift:0.0}px for death restore.");
			}
			room.UpdateCreatureNavigation();
			return;
		}

		List<NCreature> others = room.CreatureNodes
			.Where(static node => node.Entity.Side == CombatSide.Enemy && node.Entity.IsAlive)
			.Where(node => !ReferenceEquals(node, bombNode))
			.OrderBy(static node => node.GlobalPosition.X)
			.ToList();
		NCreature? anchor = others.LastOrDefault();
		if (anchor == null)
		{
			return;
		}

		float halfSum = (anchor.Visuals.Bounds.Size.X + bombNode.Visuals.Bounds.Size.X) * 0.5f;
		Vector2 pos = anchor.GlobalPosition + new Vector2(halfSum + 18f, 0f);
		float maxX = room.Size.X - bombNode.Visuals.Bounds.Size.X * 0.5f - 8f;
		if (pos.X > maxX)
		{
			pos = new Vector2(Math.Max(anchor.GlobalPosition.X, maxX), anchor.GlobalPosition.Y + anchor.Visuals.Bounds.Size.Y * 0.5f + bombNode.Visuals.Bounds.Size.Y * 0.5f + 14f);
		}
		bombNode.GlobalPosition = pos;
		room.UpdateCreatureNavigation();
	}
}

[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainGold), typeof(decimal), typeof(Player), typeof(bool))]
[HextechPatch("enemy-hex.gold-riches.gold-gained", "敌方海克斯:金币灿灿")]
internal static class GoldRichesEnemyHexHook
{
	[HarmonyPrefix]
	private static void Prefix(Player player, ref decimal amount)
	{
		if (amount <= 0m || !PackEnemyHexState.IsActive(player.RunState, typeof(GoldRichesRune))) return;
		int act = Math.Clamp(player.RunState.CurrentActIndex, 0, 2);
		// 2026-12-21：数值改 25%/40%/60%（第一/二/三幕），同步 amountAct1/2/3 与 11 语 enemyDescription。
		decimal reduction = act switch
		{
			0 => 0.25m,
			1 => 0.40m,
			2 => 0.60m,
			_ => 0.25m
		};
		amount = Math.Max(0m, amount * (1m - reduction));
	}
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ShouldGenerateTreasure))]
[HextechPatch("enemy-hex.rare-treasure.first-empty", "敌方海克斯:稀世珍宝")]
internal static class RareTreasureEnemyHexHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, Player player, ref bool __result)
	{
		if (!__result || !PackEnemyHexState.IsActive(runState, typeof(RareTreasureRune))) return;
		int act = runState.CurrentActIndex;
		if (act < 0 || act >= runState.MapPointHistory.Count) return;
		int treasureRooms = runState.MapPointHistory[act].Count(static entry => entry.HasRoomOfType(RoomType.Treasure));
		// 2026-12-21：第一/二/三幕分别让第 1/2/2 个宝箱为空（不是每幕都只空第一个）。
		int emptyChestCount = act switch
		{
			0 => 1,
			1 => 2,
			2 => 2,
			_ => 2
		};
		if (treasureRooms > 0 && treasureRooms <= emptyChestCount) __result = false;
	}
}
