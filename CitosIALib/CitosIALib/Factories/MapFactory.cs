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

		public static void CreateDefaultTerrain(ECSManager ecs, uint graphEntity)
		{
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			foreach (uint nodeEntity in graph.Nodes)
			{
				NodeTypeComponent type = ecs.GetComponent<NodeTypeComponent>(nodeEntity);
				NodeBlockedComponent blocked = ecs.GetComponent<NodeBlockedComponent>(nodeEntity);
				NodeCostComponent cost = ecs.GetComponent<NodeCostComponent>(nodeEntity);
				NodeUtility.SetNodeType(type, blocked, cost, NodeType.Plain);
			}

			ApplyRadialTerrain(ecs, graphEntity, 40, 100, 30f, NodeType.Mountain);
			ApplyRadialTerrain(ecs, graphEntity, 100, 40, 20f, NodeType.Lagoon);
			ApplyRadialTerrain(ecs, graphEntity, 100, 160, 30f, NodeType.Sand);
		}

		private static void ApplyRadialTerrain(ECSManager ecs, uint graphEntity, int centerX, int centerY, float radius, NodeType type)
		{
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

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
	}
}