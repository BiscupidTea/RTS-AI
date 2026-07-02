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

		public static void CreateForest(ECSManager ecs, uint graphEntity)
		{
			Random random = new Random(12345);
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			int left = graph.Width / 10;
			int right = graph.Width - left;

			int top = graph.Height / 10;
			int bottom = graph.Height - top;

			int middleX = graph.Width / 2;
			int middleY = graph.Height / 2;

			CreateCluster(ecs, graph, random, left, top, 260, 15, CreateTree);
			CreateCluster(ecs, graph, random, right, top, 260, 15, CreateTree);
			CreateCluster(ecs, graph, random, left, bottom, 260, 15, CreateTree);
			CreateCluster(ecs, graph, random, right, bottom, 260, 15, CreateTree);

			CreateCluster(ecs, graph, random, middleX, top, 300, 18, CreateTree);
			CreateCluster(ecs, graph, random, middleX, bottom, 300, 18, CreateTree);

			CreateCluster(ecs, graph, random, left, middleY, 220, 14, CreateTree);
			CreateCluster(ecs, graph, random, right, middleY, 220, 14, CreateTree);

			void CreateTree(int x, int y)
			{
				if (random.NextDouble() < 0.15)
				{
					ResourceFactory.CreateDeadTree(ecs, graphEntity, x, y);
				}
				else
				{
					ResourceFactory.CreateTree(ecs, graphEntity, x, y);
				}
			}
		}


		public static void CreateGoldMines(ECSManager ecs, uint graphEntity)
		{
			Random random = new Random(777);
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			int left = graph.Width / 4;
			int right = graph.Width - left;

			int top = graph.Height / 4;
			int bottom = graph.Height - top;

			int middleX = graph.Width / 2;

			CreateCluster(ecs, graph, random, left, top, 9, 4, CreateGoldMine);
			CreateCluster(ecs, graph, random, right, top, 9, 4, CreateGoldMine);
			CreateCluster(ecs, graph, random, left, bottom, 9, 4, CreateGoldMine);
			CreateCluster(ecs, graph, random, right, bottom, 9, 4, CreateGoldMine);

			CreateCluster(ecs, graph, random, middleX, top, 8, 4, CreateGoldMine);
			CreateCluster(ecs, graph, random, middleX, bottom, 8, 4, CreateGoldMine);

			void CreateGoldMine(int x, int y)
			{
				ResourceFactory.CreateGoldMine(ecs, graphEntity, x, y);
			}
		}

		private static void CreateCluster(ECSManager ecs, GridGraphComponent graph, Random random, int centerX, int centerY, int count, int radius,
			Action<int, int> createEntity)
		{
			for (int i = 0; i < count; i++)
			{
				for (int attempt = 0; attempt < 25; attempt++)
				{
					double angle = random.NextDouble() * Math.PI * 2.0;
					double distance = Math.Sqrt(random.NextDouble()) * radius;

					int x = centerX + (int)(Math.Cos(angle) * distance);
					int y = centerY + (int)(Math.Sin(angle) * distance);

					if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
					{
						continue;
					}

					NodeTypeComponent nodeType = ecs.GetComponent<NodeTypeComponent>(node);

					if (nodeType.NodeType == NodeType.Lagoon)
					{
						continue;
					}

					if (HasBlockingEntityAtPosition(ecs, x, y))
					{
						continue;
					}

					createEntity(x, y);
					break;
				}
			}
		}

		public static void CreateFish(ECSManager ecs, uint graphEntity)
		{
			Random random = new Random(456);

			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			for (int y = 0; y < graph.Height; y++)
			{
				for (int x = 0; x < graph.Width; x++)
				{
					if (!GraphUtility.TryGetNode(graph, x, y, out uint nodeEntity))
					{
						continue;
					}

					NodeTypeComponent nodeType = ecs.GetComponent<NodeTypeComponent>(nodeEntity);

					if (nodeType.NodeType != NodeType.Lagoon)
					{
						continue;
					}

					if (!IsLagoonBorder(x, y))
					{
						continue;
					}

					if (random.NextDouble() > 0.35)
					{
						continue;
					}

					ResourceFactory.CreateFish(ecs, graphEntity, nodeEntity);
				}
			}

			bool IsLagoonBorder(int x, int y)
			{
				return IsGround(x + 1, y) ||
				       IsGround(x - 1, y) ||
				       IsGround(x, y + 1) ||
				       IsGround(x, y - 1);

				bool IsGround(int nx, int ny)
				{
					if (!GraphUtility.TryGetNode(graph, nx, ny, out uint neighbour))
					{
						return false;
					}

					NodeTypeComponent neighbourType = ecs.GetComponent<NodeTypeComponent>(neighbour);

					return neighbourType.NodeType != NodeType.Lagoon;
				}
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

				if ((int)position.X != x || (int)position.Y != y)
				{
					continue;
				}

				return true;
			}

			return false;
		}
	}
}