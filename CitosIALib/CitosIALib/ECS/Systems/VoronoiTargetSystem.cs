using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class VoronoiTargetSystem<CoordType> : ECSSystem
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private ConcurrentDictionary<uint, GridGraphComponent> gridGraphs;
		private ConcurrentDictionary<uint, VoronoiMapComponent> voronoiMaps;
		private ConcurrentDictionary<uint, VoronoiSeedComponent> seeds;

		private ConcurrentDictionary<uint, VoronoiRequestComponent> requests;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positions;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movements;

		private GridGraphComponent graph;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			gridGraphs = EcsManager.GetComponents<GridGraphComponent>();
			voronoiMaps = EcsManager.GetComponents<VoronoiMapComponent>();
			requests = EcsManager.GetComponents<VoronoiRequestComponent>();
			positions = EcsManager.GetComponents<PositionComponent<CoordType>>();
			movements = EcsManager.GetComponents<MovementComponent<CoordType>>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			seeds = EcsManager.GetComponents<VoronoiSeedComponent>();

			GridGraphComponent graphLocal = null;

			foreach (KeyValuePair<uint, GridGraphComponent> pair in gridGraphs)
			{
				graphLocal = pair.Value;
				break;
			}

			if (graphLocal == null)
			{
				return;
			}

			graph = graphLocal;
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, VoronoiRequestComponent> pair in requests)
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

				if (!positions.TryGetValue(entity, out PositionComponent<CoordType> position))
				{
					continue;
				}

				if (!movements.TryGetValue(entity, out MovementComponent<CoordType> movement))
				{
					continue;
				}

				VoronoiRequestComponent request = pair.Value;

				if (request == null)
				{
					Log.LogMessage("Request is NULL for entity: " + entity);
					continue;
				}

				VoronoiKey key = new VoronoiKey
				{
					Mode = request.Mode,
					TraversalType = request.TraversalType,
					TargetEntityType = request.TargetEntityType,
					TargetNodeType = request.TargetNodeType
				};

				if (voronoiMaps == null)
				{
					Log.LogMessage("voronoiMaps dictionary is NULL");
					continue;
				}

				if (!TryGetMap(key, out VoronoiMapComponent map))
				{
					string mapName = key.Mode == VoronoiMode.Entity
						? key.TargetEntityType.ToString()
						: key.TargetNodeType.ToString();

					Log.LogMessage("Map not found: " + mapName);
					continue;
				}

				uint nodeEntity = GraphUtility.SearchNearNode(graph, position.Position.X, position.Position.Y);

				if (nodeEntity == 0)
				{
					Log.LogMessage("SearchNearNode returned 0 for entity: " + entity);
					continue;
				}

				if (!EcsManager.TryGetComponent(nodeEntity, out NodeIndexComponent nodeIndex))
				{
					Log.LogMessage("Missing NodeIndexComponent: " + nodeEntity);
					continue;
				}

				int index = nodeIndex.Index;

				if (index < 0 || index >= map.Owners.Length)
				{
					Log.LogMessage("Index out of bounds: " + index);
					continue;
				}

				uint owner = map.Owners[index];

				if (owner == uint.MaxValue)
				{
					continue;
				}

				if (seeds.TryGetValue(owner, out VoronoiSeedComponent seed))
				{
					if (!seed.Enabled)
					{
						continue;
					}
				}


				movement.TargetId = owner;
				fsm.currentBehaviour = Behaviours.Reserving;
			}
		}

		public override void PostExecute(float deltaTime)
		{
			gridGraphs = null;
			voronoiMaps = null;
			requests = null;
			positions = null;
			movements = null;
			fsmComponents = null;
			seeds = null;
		}

		private bool TryGetMap(VoronoiKey key, out VoronoiMapComponent result)
		{
			foreach (KeyValuePair<uint, VoronoiMapComponent> pair in voronoiMaps)
			{
				if (!pair.Value.Key.Equals(key))
				{
					continue;
				}

				result = pair.Value;
				return true;
			}

			result = null;

			return false;
		}
	}
}