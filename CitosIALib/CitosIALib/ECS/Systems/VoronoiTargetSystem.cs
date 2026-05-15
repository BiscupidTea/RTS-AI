using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class VoronoiTargetSystem<CoordType> : ECSSystem
		where CoordType : System.IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private ConcurrentDictionary<uint, GridGraphComponent> gridGraphs;
		private ConcurrentDictionary<uint, VoronoiMapComponent> voronoiMaps;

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

			foreach (KeyValuePair<uint, GridGraphComponent> pair in gridGraphs)
			{
				graph = pair.Value;
				break;
			}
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

				VoronoiKey key = new VoronoiKey();

				key.Mode = request.Mode;
				key.TraversalType = request.TraversalType;
				key.TargetEntityType = request.TargetEntityType;
				key.TargetNodeType = request.TargetNodeType;

				if (!TryGetMap(key, out VoronoiMapComponent map))
				{
					string mapName = key.Mode == VoronoiMode.Entity ? key.TargetEntityType.ToString() : key.TargetNodeType.ToString();
					Log.LogMessage("Map not found: " + mapName);
					continue;
				}

				uint nodeEntity = GraphUtility.SearchNearNode(graph, position.Position.X, position.Position.Y);
				NodeIndexComponent nodeIndex = EcsManager.GetComponent<NodeIndexComponent>(nodeEntity);

				int index = nodeIndex.Index;

				if (index < 0 || index >= map.Owners.Length)
				{
					continue;
				}

				uint owner = map.Owners[index];

				if (owner == uint.MaxValue)
				{
					continue;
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