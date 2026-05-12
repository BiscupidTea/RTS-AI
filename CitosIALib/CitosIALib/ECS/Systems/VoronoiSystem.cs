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
		private struct SeedRuntimeData
		{
			public int NodeId;
			public bool Enabled;
		}

		private IGraph<NodeT> graph => ServiceProvider.Instance.GetService<IGraph<NodeT>>();

		private ConcurrentDictionary<uint, VoronoiComponent> voronoiComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, FSMComponent> fsmComponents;

		private RuleMaps<NodeT, CoordType> rulesMap => ServiceProvider.Instance.GetService<RuleMaps<NodeT, CoordType>>();
		private VoronoiRegistry<NodeT, CoordType> voronoiRegistry => ServiceProvider.Instance.GetService<VoronoiRegistry<NodeT, CoordType>>();

		private readonly Dictionary<VoronoiKey, Dictionary<int, SeedRuntimeData>> runtimeSeeds =
			new Dictionary<VoronoiKey, Dictionary<int, SeedRuntimeData>>();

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
			HashSet<VoronoiKey> updatedKeys = new HashSet<VoronoiKey>();

			foreach (KeyValuePair<uint, VoronoiComponent> pair in voronoiComponents)
			{
				uint entity = pair.Key;

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> movement))
				{
					continue;
				}

				VoronoiComponent voronoi = pair.Value;

				VoronoiKey key = new VoronoiKey
				{
					TraversalType = movement.TraversalType,
					EntityType = voronoi.TargetEntityType,
					NodeType = voronoi.TargetNodeType,
					SearchEntity = voronoi.SearchEntity
				};

				if (updatedKeys.Contains(key))
				{
					continue;
				}

				updatedKeys.Add(key);

				UpdateVoronoi(key);
			}

			foreach (KeyValuePair<uint, VoronoiComponent> pair in voronoiComponents)
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					continue;
				}

				if (fsm.currentBehaviour != Behaviours.Search)
				{
					continue;
				}

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> movement))
				{
					continue;
				}

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> position))
				{
					continue;
				}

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
					continue;
				}

				NodeT currentNode = graph.SearchNearNode(position.Position.X, position.Position.Y);

				if (currentNode == null)
				{
					continue;
				}

				int ownerId = cachedVoronoi.GetOwner(currentNode.GetId());

				if (ownerId == -1)
				{
					continue;
				}

				if (!graph.TryGetNode(ownerId, out NodeT targetNode))
				{
					continue;
				}

				movement.TargetId = targetNode.GetId();

				//fsm.currentBehaviour = Behaviours.Reserving;
				fsm.transitionTransitionsFlag = TransitionsFlags.ToMove;
			}
		}

		private void UpdateVoronoi(VoronoiKey key)
		{
			if (!voronoiRegistry.TryGetVoronoi(key, out Voronoi<NodeT, CoordType> voronoi))
			{
				voronoi = new Voronoi<NodeT, CoordType>(rulesMap.Maps[key.TraversalType]);

				voronoiRegistry.RegisterVoronoi(key, voronoi);
			}

			if (!runtimeSeeds.TryGetValue(key, out Dictionary<int, SeedRuntimeData> trackedSeeds))
			{
				trackedSeeds = new Dictionary<int, SeedRuntimeData>();

				runtimeSeeds.Add(key, trackedSeeds);
			}

			HashSet<int> currentSeeds = new HashSet<int>();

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

					int nodeId = node.GetId();

					currentSeeds.Add(nodeId);

					bool enabled = true;

					if (!trackedSeeds.TryGetValue(nodeId, out SeedRuntimeData runtimeSeed))
					{
						voronoi.AddSeed(nodeId, nodeId);

						runtimeSeed = new SeedRuntimeData
						{
							NodeId = nodeId,
							Enabled = enabled
						};

						trackedSeeds.Add(nodeId, runtimeSeed);

						continue;
					}

					if (runtimeSeed.Enabled != enabled)
					{
						voronoi.SetSeedEnabled(nodeId, enabled);

						runtimeSeed.Enabled = enabled;

						trackedSeeds[nodeId] = runtimeSeed;
					}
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

					int nodeId = node.GetId();

					currentSeeds.Add(nodeId);

					bool enabled = true;

					if (!trackedSeeds.TryGetValue(nodeId, out SeedRuntimeData runtimeSeed))
					{
						voronoi.AddSeed(nodeId, nodeId);

						runtimeSeed = new SeedRuntimeData
						{
							NodeId = nodeId,
							Enabled = enabled
						};

						trackedSeeds.Add(nodeId, runtimeSeed);

						continue;
					}

					if (runtimeSeed.Enabled != enabled)
					{
						voronoi.SetSeedEnabled(nodeId, enabled);

						runtimeSeed.Enabled = enabled;

						trackedSeeds[nodeId] = runtimeSeed;
					}
				}
			}

			List<int> removedSeeds = null;

			foreach (KeyValuePair<int, SeedRuntimeData> pair in trackedSeeds)
			{
				int trackedSeedId = pair.Key;

				if (currentSeeds.Contains(trackedSeedId))
				{
					continue;
				}

				if (removedSeeds == null)
				{
					removedSeeds = new List<int>();
				}

				removedSeeds.Add(trackedSeedId);
			}

			if (removedSeeds != null)
			{
				for (int i = 0; i < removedSeeds.Count; i++)
				{
					int removedSeedId = removedSeeds[i];

					voronoi.RemoveSeed(removedSeedId);

					trackedSeeds.Remove(removedSeedId);
				}
			}
		}

		public override void PostExecute(float deltaTime)
		{
			voronoiComponents = null;
			movementComponents = null;
			positionComponents = null;
			fsmComponents = null;
		}
	}
}