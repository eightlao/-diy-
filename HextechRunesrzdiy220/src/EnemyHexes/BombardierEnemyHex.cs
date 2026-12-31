using Godot;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy220;

/// <summary>敌方「炸弹人」：敌人每累计净损失最大生命的 50%/25%/15% 召唤一只气态炸弹；场上同时最多一只。
/// 累计按当前净缺口滚动记账：存活气态炸弹在场时暂停累计，清掉后重新累计；每次召唤只兑现一段，多出的整段丢弃（不保留多段欠账）。
/// 因此清掉炸弹后必须重新累计满一段才会再召，不会因炸弹在场期间的大量伤害在清掉后每次 1 点伤害连续补召；可反复填满、反复触发，不是固定 25%/50%/75 档位只兑现一次。
/// 回血/上限缩小按当前实际净缺口回退；GainMaxHp+Heal 同增时不会重复扣减进度。
/// 与「仆从大师」/「同生共死」共存时：待复活炸弹占位期间仍按旧兼容继续累计，满段改为给它加一只气态炸弹的生命上限（只加上限，不复活、不召新炸弹）。</summary>
public sealed class BombardierEnemyPower : EnemyHexPower
{
	private const string LogTag = "Bombardier";

	// 气态炸弹召唤完成时（已含多人、敌方海克斯的生命上限加成）的上限快照。
	// 幻像炸弹死亡后再“加一个气态炸弹的生命上限”时用它做基础值，避免把已经加过的上限再滚雪球。
	private static readonly ConditionalWeakTable<Creature, StrongBox<int>> BombBaseMaxHp = new();

	// 每个能力实例（每名敌人）各自累计；值类型随 Model 浅克隆复制，避免多个敌人共享掉血进度。
	private BombardierChargeState _state;

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature != Owner
			|| creature.MaxHp <= 0
			|| Amount <= 0
			|| creature.Monster is GasBomb
			|| creature.CombatState is not { } combatState)
		{
			return;
		}

		if (!creature.IsAlive)
		{
			_state = default;
			return;
		}

		// 先看占位：存活炸弹在场时暂停累计；待复活（幻像/同生共死）炸弹按旧兼容允许继续累计（满段改为加生命上限）；
		// 其它死亡中炸弹短暂占位时也暂停。这样清掉炸弹后必须重新累计满一段，不会把在场期间的伤害当欠账连续补召。
		bool hasLiveGasBomb = combatState.Enemies.Any(static enemy => enemy is { IsAlive: true, Monster: GasBomb });
		List<Creature> dyingGasBombs = combatState.Enemies
			.Where(static enemy => !enemy.IsAlive && enemy.Monster is GasBomb)
			.ToList();
		// 仆从大师的幻像、同生共死的生命链接都会让死掉的气态炸弹留在场上（等它自己复活）。此时不能再召新炸弹——
		// 那会与死亡中的炸弹同时存在，站位也会重叠。改为给死亡中的炸弹加“一只气态炸弹的生命上限”：
		// 只加上限、不动当前生命、不复活；之后它照 Illusion 的 ReviveMove / 生命链接的 50% 复活按新上限回血。
		List<Creature> dyingRevivingBombs = dyingGasBombs
			.Where(static enemy => enemy.HasPower<IllusionPower>() || enemy.HasPower<RzdiyHex186EnemyPower>())
			.ToList();
		bool hasAnyDyingGasBomb = !hasLiveGasBomb && dyingGasBombs.Count > 0;
		bool onlyDyingReviving = hasAnyDyingGasBomb && dyingRevivingBombs.Count == dyingGasBombs.Count;
		// 回血/上限变化也会进这里：Observe 按实际缺口变化更新净进度；占位期间暂停掉血累计，但回血/上限缩小仍会回退进度。
		bool accumulateDamage = !hasLiveGasBomb && (!hasAnyDyingGasBomb || onlyDyingReviving);
		decimal actualChange = _state.Observe(creature.MaxHp, creature.CurrentHp, delta, accumulateDamage);
		if (!accumulateDamage)
		{
			// 兜底：即使旧状态/异常路径留下了多段待兑现，占位期间也丢弃多余整段，只留不足下一段的余量。
			_state.CapBelowThreshold(creature.MaxHp, Amount);
		}
		int ready = _state.ReadyTriggers(creature.MaxHp, Amount);
		decimal threshold = BombardierChargeState.ThresholdHp(creature.MaxHp, Amount);
		if (actualChange < 0m)
		{
			string pausedNote = accumulateDamage ? string.Empty : "炸弹占位中，本次掉血不计入下一段累计；";
			PackLog.Info(LogTag, $"炸弹人：{creature.CurrentHp}/{creature.MaxHp} 生命，实际掉血 {-actualChange}；{pausedNote}未兑现进度 {_state.ProgressHp:F2}/{threshold:F2} HP（{_state.ProgressPercent(creature.MaxHp):F2}%/{Amount}%），可兑现 {ready} 次。");
		}
		else if (delta > 0m || actualChange > 0m)
		{
			PackLog.Info(LogTag, $"炸弹人：{creature.CurrentHp}/{creature.MaxHp} 生命，实际回血 {actualChange}（治疗请求 {delta}）；未兑现进度 {_state.ProgressHp:F2}/{threshold:F2} HP（{_state.ProgressPercent(creature.MaxHp):F2}%/{Amount}%），可兑现 {ready} 次。");
		}

		// 只有实际掉血才可能兑现；回血/仅上限变化只更新进度，不召唤。
		if (actualChange >= 0m || ready <= 0)
		{
			return;
		}

		BombardierAction action = BombardierRules.DecideAction(hasLiveGasBomb, dyingRevivingBombs.Count > 0, hasAnyDyingGasBomb, ready);
		switch (action)
		{
			case BombardierAction.None:
			case BombardierAction.Wait:
				// 占位时只保留不足一段的余量（正常路径下占位期间已暂停累计），等后续有效掉血再判定。
				return;
			case BombardierAction.BuffDyingBombs:
				if (!_state.TryConsumeTrigger(creature.MaxHp, Amount))
				{
					return;
				}

				int applied = 0;
				try
				{
					foreach (Creature dyingBomb in dyingRevivingBombs)
					{
						int baseMaxHp = Math.Max(1, BombBaseMaxHp.TryGetValue(dyingBomb, out StrongBox<int>? baseHp) ? baseHp.Value : dyingBomb.MaxHp);
						await CreatureCmd.SetMaxHp(dyingBomb, dyingBomb.MaxHp + baseMaxHp);
						applied++;
					}
				}
				catch (Exception ex)
				{
					if (applied == 0)
					{
						_state.RefundTrigger(creature.MaxHp, Amount);
					}

					PackLog.Warn(LogTag, $"增加待复活气态炸弹上限失败：{ex.GetType().Name}: {ex.Message}");
				}

				if (applied > 0)
				{
					PackLog.Info(LogTag, $"已为 {applied} 只待复活气态炸弹增加一只炸弹的生命上限（剩余可兑现 {_state.ReadyTriggers(creature.MaxHp, Amount)} 次）。");
				}

				return;
			case BombardierAction.Summon:
				if (!_state.TryConsumeTrigger(creature.MaxHp, Amount))
				{
					return;
				}

				Creature? summoned = null;
				try
				{
					string? slot = combatState.Encounter?.GetNextSlot(combatState);
					bool hasSlot = !string.IsNullOrEmpty(slot);
					Creature bomb = await CreatureCmd.Add<GasBomb>(combatState, hasSlot ? slot : null);
					summoned = bomb;
					if (!hasSlot)
					{
						BombLayout.Place(combatState, bomb);
					}

					BombBaseMaxHp.AddOrUpdate(bomb, new StrongBox<int>(Math.Max(1, bomb.MaxHp)));
					PackLog.Info(LogTag, $"已召唤气态炸弹（当前生命 {creature.CurrentHp}/{creature.MaxHp}，剩余可兑现 {_state.ReadyTriggers(creature.MaxHp, Amount)} 次）。");
				}
				catch (Exception ex)
				{
					if (summoned == null)
					{
						_state.RefundTrigger(creature.MaxHp, Amount);
					}

					PackLog.Warn(LogTag, $"召唤气态炸弹失败：{ex.GetType().Name}: {ex.Message}");
				}

				return;
		}
	}

	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (!wasRemovalPrevented)
		{
			BombLayout.RestoreAfterDeath(creature);
		}

		return Task.CompletedTask;
	}

	/// <summary>
	/// 大多数遭遇没有给召唤物预留站位，要自己给炸弹找位置。只影响本机画面，出错时记录并保持原样。
	/// </summary>
	private static class BombLayout
	{
		private const float SecondRowGap = 14f;

		// 重排会把整排敌人左移。记下移动量，炸弹消失时移回去，多次召唤不会越移越远。
		private static readonly ConditionalWeakTable<Creature, StrongBox<float>> LeftShifts = new();

		internal static void Place(ICombatState combatState, Creature bomb)
		{
			try
			{
				if (NCombatRoom.Instance is not { } room || room.GetCreatureNode(bomb) is not { } bombNode)
				{
					return;
				}

				if (combatState.Encounter is { HasScene: true, Slots.Count: > 0 })
				{
					PlaceForSceneEncounter(room, bombNode);
				}
				else if (combatState.Encounter is not { Slots.Count: > 0 } && VanillaMembers.PositionEnemies != null)
				{
					RearrangeAll(combatState, room, bomb, bombNode);
				}
				else
				{
					PlaceBesideLastEnemy(room, bombNode);
				}

				room.UpdateCreatureNavigation();
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"Could not lay out the summoned bomb: {ex.GetType().Name}: {ex.Message}");
			}
		}

		internal static void RestoreAfterDeath(Creature creature)
		{
			if (!LeftShifts.TryGetValue(creature, out StrongBox<float>? shift))
			{
				return;
			}

			LeftShifts.Remove(creature);
			if (NCombatRoom.Instance is { } room && room.GetCreatureNodeIncludingDying(creature)?.GetParent() is Control container)
			{
				container.Position += new Vector2(shift.Value, 0f);
				room.UpdateCreatureNavigation();
			}
		}

		// 遭遇没有固定站位：用原版开场时的自动排布重排全部敌人，再按窗口比例缩放。
		// 原版只在开场和窗口大小改变时缩放，不补这一步，边上的敌人会超出屏幕点不到。
		private static void RearrangeAll(ICombatState combatState, NCombatRoom room, Creature bomb, NCreature bombNode)
		{
			Control? container = bombNode.GetParent() as Control;
			float before = container?.Position.X ?? 0f;
			VanillaMembers.PositionEnemies!.Invoke(room, [GetAliveEnemyNodes(room).ToList(), combatState.Encounter?.GetCameraScaling() ?? 1f]);
			VanillaMembers.AdjustCreatureScale?.Invoke(room, null);
			float shift = before - (container?.Position.X ?? before);
			if (shift > 0.01f)
			{
				LeftShifts.AddOrUpdate(bomb, new StrongBox<float>(shift));
			}
		}

		// 千足虫等「自定义场景 + 固定槽位」遭遇专用兼容：槽位全占满时，旧逻辑把炸弹放到最右敌人右侧，
		// 越界后掉到锚点下方（按千足虫场景标记与包围盒推算落点约 y=946，会落到手牌区/屏幕下缘，打不到）。这里只使用阵型同一行：
		// 右侧放得下优先右侧；否则放最左敌人左侧；两侧都放不下也夹在屏幕边缘的同一行，不再掉第二行。
		private static void PlaceForSceneEncounter(NCombatRoom room, NCreature bombNode)
		{
			List<NCreature> enemies = GetAliveEnemyNodes(room).Where(node => node != bombNode).ToList();
			if (enemies.Count == 0)
			{
				return;
			}

			NCreature leftmost = enemies.MinBy(static node => node.GlobalPosition.X)!;
			NCreature rightmost = enemies.MaxBy(static node => node.GlobalPosition.X)!;
			(float x, float y) = BombLayoutRules.ChooseBesideFormation(
				room.Size.X,
				bombNode.Visuals.Bounds.Size.X,
				ToFootprint(leftmost),
				ToFootprint(rightmost));
			bombNode.GlobalPosition = new Vector2(x, y);
		}

		private static BombLayoutRules.EnemyFootprint ToFootprint(NCreature node)
		{
			return new BombLayoutRules.EnemyFootprint(node.GlobalPosition.X, node.GlobalPosition.Y, node.Visuals.Bounds.Size.X);
		}

		// 遭遇有固定站位但已用完：放到最右侧敌人旁边，放不下就放到它的下方。
		private static void PlaceBesideLastEnemy(NCombatRoom room, NCreature bombNode)
		{
			NCreature? anchor = GetAliveEnemyNodes(room).Where(node => node != bombNode).MaxBy(static node => node.GlobalPosition.X);
			if (anchor == null)
			{
				return;
			}

			Vector2 anchorSize = anchor.Visuals.Bounds.Size;
			Vector2 bombSize = bombNode.Visuals.Bounds.Size;
			Vector2 position = anchor.GlobalPosition + new Vector2((anchorSize.X + bombSize.X) * 0.5f + BombLayoutRules.NeighborGap, 0f);
			float maxX = room.Size.X - bombSize.X * 0.5f - BombLayoutRules.ScreenEdgeGap;
			if (position.X > maxX)
			{
				position = new Vector2(
					Math.Max(anchor.GlobalPosition.X, maxX),
					anchor.GlobalPosition.Y + (anchorSize.Y + bombSize.Y) * 0.5f + SecondRowGap);
			}

			bombNode.GlobalPosition = position;
		}

		private static IEnumerable<NCreature> GetAliveEnemyNodes(NCombatRoom room)
		{
			return room.CreatureNodes.Where(static node => node.Entity is { Side: CombatSide.Enemy, IsAlive: true });
		}
	}
}
