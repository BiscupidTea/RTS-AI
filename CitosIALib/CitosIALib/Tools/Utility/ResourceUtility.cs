using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Factories;
using CitosIALib.Map;
using CitosIALib.Pathfinding;

namespace CitosIALib.Tools
{
	public static class ResourceUtility
	{
		public static List<ReservationSlot> CreateResourceSlots(ECSManager ecs, GridGraphComponent graph, int x, int y)
		{
			List<ReservationSlot> slots = new List<ReservationSlot>(4);

			TryAddSlot(x + 1, y);
			TryAddSlot(x - 1, y);
			TryAddSlot(x, y + 1);
			TryAddSlot(x, y - 1);

			return slots;

			void TryAddSlot(int sx, int sy)
			{
				if (!GraphUtility.TryGetNode(graph, sx, sy, out uint node))
				{
					return;
				}

				NodeTypeComponent nodeType = ecs.GetComponent<NodeTypeComponent>(node);

				if (TraversalRulesUtility.IsBlocked(TraversalType.Villager, nodeType.NodeType))
				{
					return;
				}

				ReservationSlot slot = new ReservationSlot();
				slot.NodeId = node;
				slot.WorkerId = 0;

				slots.Add(slot);
			}
		}

		public static List<ReservationSlot> CreateFishSlots(ECSManager ecs, uint graphEntity, uint lagoonNode)
		{
			List<ReservationSlot> slots = new List<ReservationSlot>(4);

			NodeCoordinateComponent<CoordinateType> coord = ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(lagoonNode);
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			int x = (int)coord.Coordinate.X;
			int y = (int)coord.Coordinate.Y;

			TryAddSlot(x + 1, y);
			TryAddSlot(x - 1, y);
			TryAddSlot(x, y + 1);
			TryAddSlot(x, y - 1);

			return slots;

			void TryAddSlot(int sx, int sy)
			{
				if (!GraphUtility.TryGetNode(graph, sx, sy, out uint node))
				{
					return;
				}

				NodeTypeComponent nodeType = ecs.GetComponent<NodeTypeComponent>(node);

				if (nodeType.NodeType == NodeType.Lagoon)
				{
					return;
				}

				if (TraversalRulesUtility.IsBlocked(TraversalType.Villager, nodeType.NodeType))
				{
					return;
				}

				ReservationSlot slot = new ReservationSlot();
				slot.NodeId = node;
				slot.WorkerId = 0;

				slots.Add(slot);
			}
		}

		public static void CreateForest(ECSManager ecs, uint graphEntity, int treeCount, int resourcesPerTree)
		{
			Random random = ServiceProvider.Instance.GetService<RandomService>().Random;

			SpawnResources(ecs, graphEntity, random, treeCount, NodeType.Plain, 8, (x, y) =>
			{
				if (random.NextDouble() < 0.15)
				{
					ResourceFactory.CreateDeadTree(ecs, graphEntity, x, y);
				}
				else
				{
					ResourceFactory.CreateTree(ecs, graphEntity, x, y, resourcesPerTree);
				}
			});
		}

		public static void CreateGoldMines(ECSManager ecs, uint graphEntity, int mineCount, int resourcesPerMine)
		{
			Random random = ServiceProvider.Instance.GetService<RandomService>().Random;

			SpawnResources(ecs, graphEntity, random, mineCount, NodeType.Mountain, 15,
				(x, y) => { ResourceFactory.CreateGoldMine(ecs, graphEntity, x, y, resourcesPerMine); });
		}

		private static void SpawnResources(ECSManager ecs, uint graphEntity, Random random, int total, NodeType terrain, int minDistanceToTown,
			Action<int, int> create)
		{
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			int created = 0;
			int attempts = 0;
			int maxAttempts = total * 100;

			while (created < total && attempts < maxAttempts)
			{
				attempts++;

				int x = random.Next(graph.Width);
				int y = random.Next(graph.Height);

				if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
				{
					continue;
				}

				NodeTypeComponent nodeType = ecs.GetComponent<NodeTypeComponent>(node);

				if (nodeType.NodeType != terrain)
				{
					continue;
				}

				if (HasBlockingEntityAtPosition(ecs, x, y))
				{
					continue;
				}

				if (IsNearTown(ecs, x, y, minDistanceToTown))
				{
					continue;
				}

				create(x, y);
				created++;
			}
		}

		public static void CreateFish(ECSManager ecs, uint graphEntity, int fishCount)
		{
			Random random = new Random(456);

			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			int created = 0;
			int attempts = 0;
			int maxAttempts = fishCount * 50;

			while (created < fishCount && attempts < maxAttempts)
			{
				attempts++;

				int x = random.Next(graph.Width);
				int y = random.Next(graph.Height);

				if (!GraphUtility.TryGetNode(graph, x, y, out uint nodeEntity))
				{
					continue;
				}

				NodeTypeComponent nodeType = ecs.GetComponent<NodeTypeComponent>(nodeEntity);

				if (nodeType.NodeType != NodeType.Lagoon)
				{
					continue;
				}

				if (!IsLagoonBorder(ecs, graph, x, y))
				{
					continue;
				}

				if (random.NextDouble() > 0.35)
				{
					continue;
				}

				ResourceFactory.CreateFish(ecs, graphEntity, nodeEntity);
				created++;
			}
		}

		private static bool IsLagoonBorder(ECSManager ecs, GridGraphComponent graph, int x, int y)
		{
			return IsGround(x + 1, y) ||
			       IsGround(x - 1, y) ||
			       IsGround(x, y + 1) ||
			       IsGround(x, y - 1);

			bool IsGround(int nx, int ny)
			{
				if (!GraphUtility.TryGetNode(graph, nx, ny, out uint node))
				{
					return false;
				}

				NodeTypeComponent type = ecs.GetComponent<NodeTypeComponent>(node);
				return type.NodeType != NodeType.Lagoon;
			}
		}

		public static bool HasBlockingEntityAtPosition(ECSManager ecs, int x, int y)
		{
			ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions = ecs.GetComponents<PositionComponent<CoordinateType>>();
			ConcurrentDictionary<uint, EntityTypeComponent> types = ecs.GetComponents<EntityTypeComponent>();

			foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> pair in positions)
			{
				uint entity = pair.Key;

				if (!types.TryGetValue(entity, out EntityTypeComponent type))
				{
					continue;
				}

				switch (type.EntityType)
				{
					case EntityType.Tree:
					case EntityType.DeadTree:
					case EntityType.GoldMine:
					case EntityType.TownCenter:
					case EntityType.Tower:
					case EntityType.ConstructionSite:
						break;

					default:
						continue;
				}

				CoordinateType position = pair.Value.Position;

				if ((int)position.X == x && (int)position.Y == y)
				{
					return true;
				}
			}

			return false;
		}

		private static bool IsNearTown(ECSManager ecs, int x, int y, int minDistance)
		{
			ConcurrentDictionary<uint, EntityTypeComponent> types = ecs.GetComponents<EntityTypeComponent>();
			ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions = ecs.GetComponents<PositionComponent<CoordinateType>>();

			foreach (KeyValuePair<uint, EntityTypeComponent> pair in types)
			{
				if (pair.Value.EntityType != EntityType.TownCenter)
				{
					continue;
				}

				if (!positions.TryGetValue(pair.Key, out PositionComponent<CoordinateType> pos))
				{
					continue;
				}

				int dx = (int)pos.Position.X - x;
				int dy = (int)pos.Position.Y - y;

				int dist = dx * dx + dy * dy;

				if (dist < minDistance * minDistance)
				{
					return true;
				}
			}

			return false;
		}
	}
}