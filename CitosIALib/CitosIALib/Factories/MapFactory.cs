using System;
using System.Collections.Generic;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.Factories
{
	public static class MapFactory
	{
		#region Data

		public static uint CreateGraph(ECSManager ecs, int width, int height, float nodeGap)
		{
			uint graphEntity = ecs.CreateEntity();

			ecs.AddComponent(graphEntity, new PersistentComponent());

			GridGraphComponent graph = new GridGraphComponent();

			graph.Width = width;
			graph.Height = height;
			graph.NodeGap = nodeGap;
			graph.Nodes = new uint[width * height];

			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					uint nodeEntity = ecs.CreateEntity();
					ecs.AddComponent(nodeEntity, new PersistentComponent());

					NodeCoordinateComponent<CoordinateType> coordinate = new NodeCoordinateComponent<CoordinateType>();

					CoordinateType coord = new CoordinateType();
					coord.Set(x * nodeGap, y * nodeGap);

					coordinate.Coordinate = coord;
					ecs.AddComponent(nodeEntity, coordinate);

					NodeBlockedComponent blocked = new NodeBlockedComponent();
					blocked.IsBlocked = false;
					ecs.AddComponent(nodeEntity, blocked);

					NodeCostComponent cost = new NodeCostComponent();
					cost.Cost = 1;
					ecs.AddComponent(nodeEntity, cost);

					NodeTypeComponent type = new NodeTypeComponent();
					type.NodeType = NodeType.Plain;
					ecs.AddComponent(nodeEntity, type);

					NodeIndexComponent index = new NodeIndexComponent();
					index.Index = y * width + x;
					ecs.AddComponent(nodeEntity, index);

					graph.Nodes[y * width + x] = nodeEntity;
				}
			}

			ecs.AddComponent(graphEntity, graph);
			return graphEntity;
		}

		public static void BuildNeighbours(ECSManager ecs, uint graphEntity)
		{
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			for (int y = 0; y < graph.Height; y++)
			{
				for (int x = 0; x < graph.Width; x++)
				{
					uint nodeEntity = GraphUtility.GetNode(graph, x, y);

					List<uint> neighbours = new List<uint>(4);

					AddNeighbour(x - 1, y);
					AddNeighbour(x + 1, y);
					AddNeighbour(x, y - 1);
					AddNeighbour(x, y + 1);

					NodeNeighboursComponent component = new NodeNeighboursComponent();
					component.Neighbours = neighbours.ToArray();

					ecs.AddComponent(nodeEntity, component);

					void AddNeighbour(int nx, int ny)
					{
						if (!GraphUtility.TryGetNode(graph, nx, ny, out uint neighbour))
						{
							return;
						}

						neighbours.Add(neighbour);
					}
				}
			}
		}

		public static uint CreateVoronoiMap(ECSManager ecs, TraversalType traversalType, VoronoiGroup group)
		{
			uint entity = ecs.CreateEntity();
			ecs.AddComponent(entity, new PersistentComponent());
			VoronoiMapComponent map = new VoronoiMapComponent();

			map.Key = new VoronoiKey
			{
				TraversalType = traversalType,
				Group = group
			};

			map.IsDirty = true;

			ecs.AddComponent(entity, map);

			return entity;
		}

		#endregion

		public static void CreateTerrain(ECSManager ecs, uint graphEntity)
		{
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			ResetTerrain(ecs, graph);

			int mountainRadius = Math.Min(graph.Width, graph.Height) * 15 / 100;
			int lagoonRadius = Math.Min(graph.Width, graph.Height) * 10 / 100;
			int desertRadius = Math.Min(graph.Width, graph.Height) * 18 / 100;

			int riverWidth = Math.Max(5, Math.Min(graph.Width, graph.Height) * 3 / 100);
			int bridgeWidth = Math.Max(4, graph.Width * 2 / 100);

			CreateMountains(ecs, graph, mountainRadius);
			CreateLagoons(ecs, graph, lagoonRadius);
			CreateRiver(ecs, graph, riverWidth);
			CreateBridges(ecs, graph, riverWidth, bridgeWidth);
			CreateDesert(ecs, graph, desertRadius);
		}

		private static void CreateMountains(ECSManager ecs, GridGraphComponent graph, int radius)
		{
			ApplyRadialTerrain(ecs, graph, graph.Width * 20 / 100, graph.Height * 25 / 100, radius, NodeType.Mountain);
			ApplyRadialTerrain(ecs, graph, graph.Width * 80 / 100, graph.Height * 25 / 100, radius, NodeType.Mountain);
		}

		private static void CreateLagoons(ECSManager ecs, GridGraphComponent graph, int radius)
		{
			ApplyRadialTerrain(ecs, graph, graph.Width * 25 / 100, graph.Height * 75 / 100, radius, NodeType.Lagoon);
			ApplyRadialTerrain(ecs, graph, graph.Width * 75 / 100, graph.Height * 75 / 100, radius, NodeType.Lagoon);
		}

		private static void CreateDesert(ECSManager ecs, GridGraphComponent graph, int radius)
		{
			ApplyRadialTerrain(ecs, graph, graph.Width * 50 / 100, graph.Height * 20 / 100, radius, NodeType.Sand);
		}

		private static void CreateRiver(ECSManager ecs, GridGraphComponent graph, int riverWidth)
		{
			int centerY = graph.Height / 2;

			for (int x = 0; x < graph.Width; x++)
			{
				for (int offset = -riverWidth / 2; offset <= riverWidth / 2; offset++)
				{
					int y = centerY + offset;

					if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
					{
						continue;
					}

					NodeTypeComponent nodeType = ecs.GetComponent<NodeTypeComponent>(node);
					NodeBlockedComponent blocked = ecs.GetComponent<NodeBlockedComponent>(node);
					NodeCostComponent cost = ecs.GetComponent<NodeCostComponent>(node);

					NodeUtility.SetNodeType(nodeType, blocked, cost, NodeType.Lagoon);
				}
			}
		}

		private static void CreateBridges(ECSManager ecs, GridGraphComponent graph, int riverWidth, int bridgeWidth)
		{
			int riverCenterY = graph.Height / 2;

			CreateBridge(ecs, graph, graph.Width * 25 / 100, riverCenterY, bridgeWidth, riverWidth);
			CreateBridge(ecs, graph, graph.Width * 50 / 100, riverCenterY, bridgeWidth, riverWidth);
			CreateBridge(ecs, graph, graph.Width * 75 / 100, riverCenterY, bridgeWidth, riverWidth);
		}

		private static void ResetTerrain(ECSManager ecs, GridGraphComponent graph)
		{
			foreach (uint nodeEntity in graph.Nodes)
			{
				NodeTypeComponent type = ecs.GetComponent<NodeTypeComponent>(nodeEntity);
				NodeBlockedComponent blocked = ecs.GetComponent<NodeBlockedComponent>(nodeEntity);
				NodeCostComponent cost = ecs.GetComponent<NodeCostComponent>(nodeEntity);

				NodeUtility.SetNodeType(type, blocked, cost, NodeType.Plain);
			}
		}

		private static void ApplyRadialTerrain(ECSManager ecs, GridGraphComponent graph, int centerX, int centerY, float radius, NodeType type)
		{
			foreach (uint nodeEntity in graph.Nodes)
			{
				NodeCoordinateComponent<CoordinateType> coordinate = ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);

				CoordinateType coord = coordinate.Coordinate;

				float dx = coord.X - centerX;
				float dy = coord.Y - centerY;

				float distance = (float)Math.Sqrt(dx * dx + dy * dy);

				if (distance > radius)
				{
					continue;
				}

				NodeTypeComponent nodeType = ecs.GetComponent<NodeTypeComponent>(nodeEntity);
				NodeBlockedComponent blocked = ecs.GetComponent<NodeBlockedComponent>(nodeEntity);
				NodeCostComponent cost = ecs.GetComponent<NodeCostComponent>(nodeEntity);

				NodeUtility.SetNodeType(nodeType, blocked, cost, type);
			}
		}

		private static void CreateBridge(ECSManager ecs, GridGraphComponent graph, int centerX, int riverCenterY, int width, int height)
		{
			for (int x = centerX - width / 2; x <= centerX + width / 2; x++)
			{
				for (int y = riverCenterY - height / 2; y <= riverCenterY + height / 2; y++)
				{
					if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
					{
						continue;
					}

					NodeTypeComponent nodeType = ecs.GetComponent<NodeTypeComponent>(node);
					NodeBlockedComponent blocked = ecs.GetComponent<NodeBlockedComponent>(node);
					NodeCostComponent cost = ecs.GetComponent<NodeCostComponent>(node);

					NodeUtility.SetNodeType(nodeType, blocked, cost, NodeType.Plain);
				}
			}
		}
	}
}