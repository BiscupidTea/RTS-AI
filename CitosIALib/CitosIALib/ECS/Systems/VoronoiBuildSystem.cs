using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class VoronoiBuildSystem<CoordType> : ECSSystem
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private struct VoronoiNode
		{
			public int Index;
			public int Cost;
		}

		private ConcurrentDictionary<uint, GridGraphComponent> gridGraphs;
		private ConcurrentDictionary<uint, VoronoiMapComponent> voronoiMaps;

		private ConcurrentDictionary<uint, VoronoiSeedComponent> seeds;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positions;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypes;

		private ConcurrentDictionary<uint, NodeTypeComponent> nodeTypes;
		private ConcurrentDictionary<uint, NodeCostComponent> nodeCosts;

		private GridGraphComponent graph;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			gridGraphs = EcsManager.GetComponents<GridGraphComponent>();
			voronoiMaps = EcsManager.GetComponents<VoronoiMapComponent>();

			seeds = EcsManager.GetComponents<VoronoiSeedComponent>();
			positions = EcsManager.GetComponents<PositionComponent<CoordType>>();
			entityTypes = EcsManager.GetComponents<EntityTypeComponent>();

			nodeTypes = EcsManager.GetComponents<NodeTypeComponent>();
			nodeCosts = EcsManager.GetComponents<NodeCostComponent>();

			foreach (KeyValuePair<uint, GridGraphComponent> pair in gridGraphs)
			{
				graph = pair.Value;
				break;
			}
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, VoronoiMapComponent> pair in voronoiMaps)
			{
				VoronoiMapComponent map = pair.Value;

				if (map.IsDirty)
				{
					string mapRebuilding = map.Key.Mode == VoronoiMode.Entity
						? map.Key.TargetEntityType.ToString()
						: map.Key.TargetNodeType.ToString();

					Log.LogMessage($"Full rebuild voronoi: {mapRebuilding}");

					BuildMap(map);

					map.IsDirty = false;
					map.DirtySeeds.Clear();

					continue;
				}

				if (map.DirtySeeds.Count > 0)
				{
					Log.LogMessage($"Partial rebuild seeds: {map.DirtySeeds.Count}");

					PartialRebuild(map);

					map.DirtySeeds.Clear();
				}
			}
		}

		public override void PostExecute(float deltaTime)
		{
			gridGraphs = null;
			voronoiMaps = null;

			seeds = null;
			positions = null;
			entityTypes = null;

			nodeTypes = null;
			nodeCosts = null;
		}

		private void BuildMap(VoronoiMapComponent map)
		{
			int nodeCount = graph.Nodes.Length;

			if (map.Owners == null || map.Owners.Length != nodeCount)
			{
				map.Owners = new uint[nodeCount];
			}

			if (map.Costs == null || map.Costs.Length != nodeCount)
			{
				map.Costs = new int[nodeCount];
			}

			for (int i = 0; i < nodeCount; i++)
			{
				map.Owners[i] = uint.MaxValue;
				map.Costs[i] = int.MaxValue;
			}

			PriorityQueue<VoronoiNode, int> open = new PriorityQueue<VoronoiNode, int>();
			if (map.Key.Mode == VoronoiMode.Entity)
			{
				AddEntitySeeds(map, open);
			}
			else
			{
				AddNodeSeeds(map, open);
			}

			ExpandVoronoi(map, open);
		}

		private void AddEntitySeeds(VoronoiMapComponent map, PriorityQueue<VoronoiNode, int> open)
		{
			foreach (KeyValuePair<uint, VoronoiSeedComponent> pair in seeds)
			{
				uint entity = pair.Key;

				if (!pair.Value.Enabled)
				{
					continue;
				}

				if (!entityTypes.TryGetValue(entity, out EntityTypeComponent type))
				{
					continue;
				}

				if (type.EntityType != map.Key.TargetEntityType)
				{
					continue;
				}

				if (!positions.TryGetValue(entity, out PositionComponent<CoordType> position))
				{
					continue;
				}

				uint nodeEntity = GraphUtility.SearchNearNode(graph, position.Position.X, position.Position.Y);

				NodeIndexComponent nodeIndex = EcsManager.GetComponent<NodeIndexComponent>(nodeEntity);
				int index = nodeIndex.Index;

				map.Owners[index] = entity;
				map.Costs[index] = 0;

				open.Enqueue(new VoronoiNode { Index = index, Cost = 0 }, 0);
			}
		}

		private void AddNodeSeeds(VoronoiMapComponent map, PriorityQueue<VoronoiNode, int> open)
		{
			for (int i = 0; i < graph.Nodes.Length; i++)
			{
				uint nodeEntity = graph.Nodes[i];
				NodeTypeComponent type = nodeTypes[nodeEntity];

				if (type.NodeType != map.Key.TargetNodeType)
				{
					continue;
				}

				map.Owners[i] = nodeEntity;
				map.Costs[i] = 0;

				open.Enqueue(new VoronoiNode { Index = i, Cost = 0 }, 0);
			}
		}

		private void PartialRebuild(VoronoiMapComponent map)
		{
			Queue<int> invalidatedNodes = new Queue<int>();

			foreach (uint seedEntity in map.DirtySeeds)
			{
				InvalidateSeedRegion(map, seedEntity, invalidatedNodes);
			}

			PriorityQueue<VoronoiNode, int> open = new PriorityQueue<VoronoiNode, int>();

			CollectBorderNodes(map, invalidatedNodes, open);
			ExpandVoronoi(map, open);
		}

		private void InvalidateSeedRegion(VoronoiMapComponent map, uint seedEntity, Queue<int> invalidatedNodes)
		{
			for (int i = 0; i < map.Owners.Length; i++)
			{
				if (map.Owners[i] != seedEntity)
				{
					continue;
				}

				map.Owners[i] = uint.MaxValue;
				map.Costs[i] = int.MaxValue;

				invalidatedNodes.Enqueue(i);
			}
		}

		private void CollectBorderNodes(VoronoiMapComponent map, Queue<int> invalidatedNodes, PriorityQueue<VoronoiNode, int> open)
		{
			HashSet<int> visited = new HashSet<int>();

			while (invalidatedNodes.Count > 0)
			{
				int index = invalidatedNodes.Dequeue();

				if (!visited.Add(index))
				{
					continue;
				}

				uint nodeEntity = graph.Nodes[index];

				NodeNeighboursComponent neighbours = EcsManager.GetComponent<NodeNeighboursComponent>(nodeEntity);

				for (int i = 0; i < neighbours.Neighbours.Length; i++)
				{
					uint neighbourEntity = neighbours.Neighbours[i];

					NodeIndexComponent neighbourIndex = EcsManager.GetComponent<NodeIndexComponent>(neighbourEntity);

					int nextIndex = neighbourIndex.Index;
					uint owner = map.Owners[nextIndex];

					if (owner == uint.MaxValue)
					{
						continue;
					}

					open.Enqueue(new VoronoiNode { Index = nextIndex, Cost = map.Costs[nextIndex] }, map.Costs[nextIndex]);
				}
			}
		}

		private void ExpandVoronoi(VoronoiMapComponent map, PriorityQueue<VoronoiNode, int> open)
		{
			while (open.Count > 0)
			{
				VoronoiNode current = open.Dequeue();

				if (current.Cost > map.Costs[current.Index])
				{
					continue;
				}

				uint owner = map.Owners[current.Index];
				uint currentNodeEntity = graph.Nodes[current.Index];

				NodeTypeComponent currentType = nodeTypes[currentNodeEntity];
				NodeNeighboursComponent neighbours = EcsManager.GetComponent<NodeNeighboursComponent>(currentNodeEntity);

				for (int i = 0; i < neighbours.Neighbours.Length; i++)
				{
					uint neighbourEntity = neighbours.Neighbours[i];

					NodeIndexComponent neighbourIndex = EcsManager.GetComponent<NodeIndexComponent>(neighbourEntity);
					int nextIndex = neighbourIndex.Index;
					NodeTypeComponent nextType = nodeTypes[neighbourEntity];
					if (TraversalRulesUtility.IsBlocked(map.Key.TraversalType, nextType.NodeType))
					{
						continue;
					}

					NodeCostComponent nodeCost = nodeCosts[neighbourEntity];

					int traversalCost = TraversalRulesUtility.GetAdditionalCost(map.Key.TraversalType, currentType.NodeType, nextType.NodeType);

					int terrainCost = nodeCost.Cost;

					int newCost = current.Cost + terrainCost + traversalCost;

					if (newCost >= map.Costs[nextIndex])
					{
						continue;
					}

					map.Costs[nextIndex] = newCost;
					map.Owners[nextIndex] = owner;

					open.Enqueue(new VoronoiNode { Index = nextIndex, Cost = newCost }, newCost);
				}
			}
		}
	}
}