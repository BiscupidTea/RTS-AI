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

		public static bool IsLagoonBorder(ECSManager ecs, GridGraphComponent graph, int x, int y)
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

		public static void CreateForest(ECSManager ecs, uint graphEntity)
		{
			ResourceFactory.CreateTree(ecs, graphEntity, 22, 92);
			ResourceFactory.CreateTree(ecs, graphEntity, 24, 96);
			ResourceFactory.CreateTree(ecs, graphEntity, 26, 101);
			ResourceFactory.CreateTree(ecs, graphEntity, 28, 105);
			ResourceFactory.CreateTree(ecs, graphEntity, 31, 109);
			ResourceFactory.CreateTree(ecs, graphEntity, 34, 104);
			ResourceFactory.CreateTree(ecs, graphEntity, 36, 99);
			ResourceFactory.CreateTree(ecs, graphEntity, 33, 94);
			ResourceFactory.CreateTree(ecs, graphEntity, 29, 90);
			ResourceFactory.CreateTree(ecs, graphEntity, 25, 88);
			ResourceFactory.CreateTree(ecs, graphEntity, 38, 108);
			ResourceFactory.CreateTree(ecs, graphEntity, 40, 103);
			ResourceFactory.CreateTree(ecs, graphEntity, 42, 97);
			ResourceFactory.CreateTree(ecs, graphEntity, 39, 92);

			ResourceFactory.CreateTree(ecs, graphEntity, 160, 90);
			ResourceFactory.CreateTree(ecs, graphEntity, 163, 94);
			ResourceFactory.CreateTree(ecs, graphEntity, 166, 99);
			ResourceFactory.CreateTree(ecs, graphEntity, 169, 103);
			ResourceFactory.CreateTree(ecs, graphEntity, 172, 107);
			ResourceFactory.CreateTree(ecs, graphEntity, 176, 104);
			ResourceFactory.CreateTree(ecs, graphEntity, 178, 99);
			ResourceFactory.CreateTree(ecs, graphEntity, 174, 94);
			ResourceFactory.CreateTree(ecs, graphEntity, 170, 89);
			ResourceFactory.CreateTree(ecs, graphEntity, 165, 87);
			ResourceFactory.CreateTree(ecs, graphEntity, 181, 108);
			ResourceFactory.CreateTree(ecs, graphEntity, 184, 103);
			ResourceFactory.CreateTree(ecs, graphEntity, 186, 97);
			ResourceFactory.CreateTree(ecs, graphEntity, 182, 92);

			ResourceFactory.CreateTree(ecs, graphEntity, 90, 160);
			ResourceFactory.CreateTree(ecs, graphEntity, 94, 163);
			ResourceFactory.CreateTree(ecs, graphEntity, 99, 166);
			ResourceFactory.CreateTree(ecs, graphEntity, 103, 169);
			ResourceFactory.CreateTree(ecs, graphEntity, 107, 172);
			ResourceFactory.CreateTree(ecs, graphEntity, 104, 176);
			ResourceFactory.CreateTree(ecs, graphEntity, 99, 179);
			ResourceFactory.CreateTree(ecs, graphEntity, 94, 175);
			ResourceFactory.CreateTree(ecs, graphEntity, 89, 171);
			ResourceFactory.CreateTree(ecs, graphEntity, 87, 166);
			ResourceFactory.CreateTree(ecs, graphEntity, 108, 181);
			ResourceFactory.CreateTree(ecs, graphEntity, 103, 184);
			ResourceFactory.CreateTree(ecs, graphEntity, 97, 186);
			ResourceFactory.CreateTree(ecs, graphEntity, 92, 182);
		}

		public static void CreateGoldMines(ECSManager ecs, uint graphEntity)
		{
			ResourceFactory.CreateGoldMine(ecs, graphEntity, 70, 70);
			ResourceFactory.CreateGoldMine(ecs, graphEntity, 74, 73);
			ResourceFactory.CreateGoldMine(ecs, graphEntity, 78, 76);

			ResourceFactory.CreateGoldMine(ecs, graphEntity, 140, 120);
			ResourceFactory.CreateGoldMine(ecs, graphEntity, 144, 124);
			ResourceFactory.CreateGoldMine(ecs, graphEntity, 148, 127);

			ResourceFactory.CreateGoldMine(ecs, graphEntity, 120, 170);
			ResourceFactory.CreateGoldMine(ecs, graphEntity, 124, 173);
			ResourceFactory.CreateGoldMine(ecs, graphEntity, 128, 176);
		}

		public static void CreateFishInLagoonBorders(ECSManager ecs, uint graphEntity)
		{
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

					if (!IsLagoonBorder(ecs, graph, x, y))
					{
						continue;
					}

					ResourceFactory.CreateFish(ecs, graphEntity, nodeEntity);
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