using Godot;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy180;

/// <summary>敌方「炸弹人」：敌人已损失生命达到最大生命的 50%/25%/15%（即层数）时，召唤一只气态炸弹，每名敌人一次，场上同时最多一只。</summary>
public sealed class BombardierEnemyPower : EnemyHexPower
{
	private const string LogTag = "Bombardier";

	private bool _triggered;

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (_triggered
			|| delta >= 0m
			|| creature != Owner
			|| !creature.IsAlive
			|| creature.MaxHp <= 0
			|| Amount <= 0
			|| creature.Monster is GasBomb
			|| (creature.MaxHp - creature.CurrentHp) * 100m / creature.MaxHp < Amount
			|| creature.CombatState is not { } combatState

			// 场上已有炸弹时先不消耗触发机会，等它消失后下一次失去生命再召唤。
			|| combatState.Enemies.Any(static enemy => enemy is { IsAlive: true, Monster: GasBomb }))
		{
			return;
		}

		_triggered = true;
		string? slot = combatState.Encounter?.GetNextSlot(combatState);
		bool hasSlot = !string.IsNullOrEmpty(slot);
		Creature bomb = await CreatureCmd.Add<GasBomb>(combatState, hasSlot ? slot : null);
		if (!hasSlot)
		{
			BombLayout.Place(combatState, bomb);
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
		private const float NeighborGap = 18f;
		private const float ScreenEdgeGap = 8f;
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

				if (combatState.Encounter is not { Slots.Count: > 0 } && VanillaMembers.PositionEnemies != null)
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
			Vector2 position = anchor.GlobalPosition + new Vector2((anchorSize.X + bombSize.X) * 0.5f + NeighborGap, 0f);
			float maxX = room.Size.X - bombSize.X * 0.5f - ScreenEdgeGap;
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
