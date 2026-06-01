using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Events;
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

		private ConcurrentDictionary<uint, GridGraphComponent> gridGraphComponents;
		private ConcurrentDictionary<uint, VoronoiMapComponent> voronoiMapComponents;

		private ConcurrentDictionary<uint, VoronoiSeedComponent> voronoiSeedComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;

		private ConcurrentDictionary<uint, NodeTypeComponent> nodeTypeComponents;
		private ConcurrentDictionary<uint, NodeCostComponent> nodeCostComponents;

		private GridGraphComponent gridGraphComponent;
		private EventBus eventBus;

		public override void Initialize()
		{
			eventBus = ServiceProvider.Instance.GetService<EventBus>();

			eventBus.Subscribe<ComponentAddedEvent<VoronoiSeedComponent>>(OnSeedAdded);
			eventBus.Subscribe<EntityDestroyedEvent>(OnEntityDestroyed);
		}

		public override void PreExecute(float deltaTime)
		{
			gridGraphComponents = EcsManager.GetComponents<GridGraphComponent>();
			voronoiMapComponents = EcsManager.GetComponents<VoronoiMapComponent>();

			voronoiSeedComponents = EcsManager.GetComponents<VoronoiSeedComponent>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();

			nodeTypeComponents = EcsManager.GetComponents<NodeTypeComponent>();
			nodeCostComponents = EcsManager.GetComponents<NodeCostComponent>();

			foreach (KeyValuePair<uint, GridGraphComponent> pair in gridGraphComponents)
			{
				gridGraphComponent = pair.Value;
				break;
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(voronoiMapComponents, pair =>
			{
				VoronoiMapComponent map = pair.Value;

				if (map.IsDirty)
				{
					Log.LogMessage($"Full rebuild voronoi: {map.Key.TargetEntityType}");

					BuildMap(map);

					map.IsDirty = false;
					map.DirtySeeds.Clear();

					return;
				}

				if (map.DirtySeeds.Count > 0)
				{
					Log.LogMessage($"Partial rebuild seeds: {map.DirtySeeds.Count}");
					
					PartialRebuild(map);

					map.DirtySeeds.Clear();
				}

				MarkDisabledSeedsAsDestroyable(map);
			});
		}

		public override void PostExecute(float deltaTime)
		{
			gridGraphComponents = null;
			voronoiMapComponents = null;

			voronoiSeedComponents = null;
			positionComponents = null;
			entityTypeComponents = null;

			nodeTypeComponents = null;
			nodeCostComponents = null;
		}
		
		public override void Dispose()
		{
			eventBus.Unsubscribe<ComponentAddedEvent<VoronoiSeedComponent>>(OnSeedAdded);
			eventBus.Unsubscribe<EntityDestroyedEvent>(OnEntityDestroyed);
		}
		
		private void MarkDisabledSeedsAsDestroyable(VoronoiMapComponent map)
		{
			foreach (KeyValuePair<uint, VoronoiSeedComponent> pair in voronoiSeedComponents)
			{
				uint entity = pair.Key;
				VoronoiSeedComponent seed = pair.Value;

				if (seed.Enabled)
				{
					continue;
				}

				if (seed.CanBeDestroyed)
				{
					continue;
				}

				if (!entityTypeComponents.TryGetValue(entity, out EntityTypeComponent type))
				{
					continue;
				}

				if (type.EntityType != map.Key.TargetEntityType)
				{
					continue;
				}

				bool stillReferenced = false;

				foreach (uint t in map.Owners)
				{
					if (t == entity)
					{
						stillReferenced = true;
						break;
					}
				}

				if (stillReferenced)
				{
					continue;
				}

				seed.CanBeDestroyed = true;
			}
		}

		private void BuildMap(VoronoiMapComponent map)
		{
			int nodeCount = gridGraphComponent.Nodes.Length;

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

			AddEntitySeeds(map, open);
			ExpandVoronoi(map, open);
		}

		private void AddEntitySeeds(VoronoiMapComponent map, PriorityQueue<VoronoiNode, int> open)
		{
			foreach (KeyValuePair<uint, VoronoiSeedComponent> pair in voronoiSeedComponents)
			{
				uint entity = pair.Key;

				if (!pair.Value.Enabled)
				{
					continue;
				}

				if (!entityTypeComponents.TryGetValue(entity, out EntityTypeComponent type))
				{
					continue;
				}

				if (type.EntityType != map.Key.TargetEntityType)
				{
					continue;
				}

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> position))
				{
					continue;
				}

				uint nodeEntity = GraphUtility.SearchNearNode(gridGraphComponent, position.Position.X, position.Position.Y);
				NodeIndexComponent nodeIndex = EcsManager.GetComponent<NodeIndexComponent>(nodeEntity);

				int index = nodeIndex.Index;

				map.Owners[index] = entity;
				map.Costs[index] = 0;

				open.Enqueue(
					new VoronoiNode
					{
						Index = index,
						Cost = 0
					},
					0);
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

				uint nodeEntity = gridGraphComponent.Nodes[index];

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
				uint currentNodeEntity = gridGraphComponent.Nodes[current.Index];

				NodeTypeComponent currentType = nodeTypeComponents[currentNodeEntity];
				NodeNeighboursComponent neighbours = EcsManager.GetComponent<NodeNeighboursComponent>(currentNodeEntity);

				for (int i = 0; i < neighbours.Neighbours.Length; i++)
				{
					uint neighbourEntity = neighbours.Neighbours[i];

					NodeIndexComponent neighbourIndex = EcsManager.GetComponent<NodeIndexComponent>(neighbourEntity);
					int nextIndex = neighbourIndex.Index;
					NodeTypeComponent nextType = nodeTypeComponents[neighbourEntity];
					if (TraversalRulesUtility.IsBlocked(map.Key.TraversalType, nextType.NodeType))
					{
						continue;
					}

					NodeCostComponent nodeCost = nodeCostComponents[neighbourEntity];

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
		
		private void OnSeedAdded(in ComponentAddedEvent<VoronoiSeedComponent> data)
		{
			if (!EcsManager.TryGetComponent(data.EntityId, out EntityTypeComponent type))
			{
				return;
			}

			MarkMapsDirty(type.EntityType);
		}
		
		private void OnEntityDestroyed(in EntityDestroyedEvent data)
		{
			ConcurrentDictionary<uint, VoronoiMapComponent> maps =
				EcsManager.GetComponents<VoronoiMapComponent>();

			VoronoiUtility.MarkSeedDirty(maps, data.EntityType, data.EntityId);
		}
		
		private void MarkMapsDirty(EntityType entityType)
		{
			ConcurrentDictionary<uint, VoronoiMapComponent> maps = EcsManager.GetComponents<VoronoiMapComponent>();
			foreach (KeyValuePair<uint, VoronoiMapComponent> pair in maps)
			{
				VoronoiMapComponent map = pair.Value;

				if (map.Key.TargetEntityType != entityType)
				{
					continue;
				}

				map.IsDirty = true;
			}
		}
	}
}