using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class VoronoiSystem<NodeT, CoordType> : ECSSystem
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private IGraph<NodeT> graph => ServiceProvider.Instance.GetService<IGraph<NodeT>>();

		private ConcurrentDictionary<uint, VoronoiComponent> voronoiComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, FSMComponent> fsmComponents;

		private RuleMaps<NodeT, CoordType> rulesMap => ServiceProvider.Instance.GetService<RuleMaps<NodeT, CoordType>>();
		private VoronoiRegistry<NodeT, CoordType> voronoiRegistry => ServiceProvider.Instance.GetService<VoronoiRegistry<NodeT, CoordType>>();

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			voronoiComponents = EcsManager.GetComponents<VoronoiComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, VoronoiComponent> pair in voronoiComponents)
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
					continue;

				if (fsm.currentBehaviour != Behaviours.Search)
					continue;

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> movement))
					continue;

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> position))
					continue;

				VoronoiComponent voronoi = pair.Value;

				VoronoiKey key = new VoronoiKey
				{
					TraversalType = movement.TraversalType,
					EntityType = voronoi.TargetEntityType,
					NodeType = voronoi.TargetNodeType,
					SearchEntity = voronoi.SearchEntity
				};

				if (!voronoiRegistry.TryGetVoronoi(key, out Voronoi<NodeT, CoordType> cachedVoronoi))
				{
					cachedVoronoi = new Voronoi<NodeT, CoordType>(graph, rulesMap.Maps[movement.TraversalType]);
					voronoiRegistry.RegisterVoronoi(key, cachedVoronoi);
					GenerateVoronoi(key, cachedVoronoi);
				}

				NodeT currentNode = graph.SearchNearNode(position.Position.X, position.Position.Y);
				
				int ownerId = cachedVoronoi.GetOwner(currentNode);
				
				if (ownerId == -1)
				{
					continue;
				}

				NodeT targetNode = graph.GetNodeById(ownerId);
				
				movement.TargetPosition = targetNode.GetCoordinate();

				fsm.transitionTransitionsFlag = TransitionsFlags.ToMove;
			}
		}

		private void GenerateVoronoi(VoronoiKey key, Voronoi<NodeT, CoordType> voronoi)
		{
			List<Voronoi<NodeT, CoordType>.VoronoiSeed> seeds = new List<Voronoi<NodeT, CoordType>.VoronoiSeed>();

			if (key.SearchEntity)
			{
				List<uint> entities = EcsManager.GetEntitiesByType(key.EntityType);

				for (int i = 0; i < entities.Count; i++)
				{
					uint entity = entities[i];

					if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> position))
					{
						continue;
					}

					NodeT node = graph.SearchNearNode(position.Position.X, position.Position.Y);

					if (node == null)
					{
						continue;
					}

					Voronoi<NodeT, CoordType>.VoronoiSeed seed = new Voronoi<NodeT, CoordType>.VoronoiSeed
					{
						Id = node.GetId(),
						OriginNode = node
					};

					seeds.Add(seed);
				}
			}
			else
			{
				foreach (NodeT node in graph)
				{
					if (node.GetNodeType() != key.NodeType)
					{
						continue;
					}

					Voronoi<NodeT, CoordType>.VoronoiSeed seed = new Voronoi<NodeT, CoordType>.VoronoiSeed
					{
						Id = node.GetId(),
						OriginNode = node
					};

					seeds.Add(seed);
				}
			}

			voronoi.Generate(seeds);
		}

		public override void PostExecute(float deltaTime)
		{
			voronoiComponents = null;
			movementComponents = null;
		}
	}
}