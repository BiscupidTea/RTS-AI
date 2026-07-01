using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class VoronoiTargetSystem<CoordType> : ECSSystem
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private ConcurrentDictionary<uint, GridGraphComponent> gridGraphComponents;
		private ConcurrentDictionary<uint, VoronoiMapComponent> voronoiMapComponents;
		private ConcurrentDictionary<uint, VoronoiSeedComponent> voronoiSeedComponents;

		private ConcurrentDictionary<uint, ResourceSourceComponent> resourceSourceComponents;
		private ConcurrentDictionary<uint, ConstructionSiteComponent> constructionSiteComponents;

		private ConcurrentDictionary<uint, VoronoiRequestComponent> voronoiRequestComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;

		private GridGraphComponent gridGraphComponent;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			gridGraphComponents = EcsManager.GetComponents<GridGraphComponent>();
			voronoiMapComponents = EcsManager.GetComponents<VoronoiMapComponent>();
			voronoiRequestComponents = EcsManager.GetComponents<VoronoiRequestComponent>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			voronoiSeedComponents = EcsManager.GetComponents<VoronoiSeedComponent>();
			resourceSourceComponents = EcsManager.GetComponents<ResourceSourceComponent>();
			constructionSiteComponents = EcsManager.GetComponents<ConstructionSiteComponent>();

			GridGraphComponent graphLocal = null;

			foreach (KeyValuePair<uint, GridGraphComponent> pair in gridGraphComponents)
			{
				graphLocal = pair.Value;
				break;
			}

			if (graphLocal == null)
			{
				return;
			}

			gridGraphComponent = graphLocal;
		}

		public override void Execute(float deltaTime)
		{
			if (gridGraphComponent == null)
			{
				Log.LogMessage("Graph is NULL");
				return;
			}

			Parallel.ForEach(voronoiRequestComponents, pair =>
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Search ||
				    fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> position))
				{
					return;
				}

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> movement))
				{
					return;
				}

				VoronoiRequestComponent request = pair.Value;

				if (request == null)
				{
					Log.LogMessage("Request is NULL for entity: " + entity);
					return;
				}

				VoronoiKey key = new VoronoiKey
				{
					TraversalType = request.TraversalType,
					Group = request.Group,
				};

				if (!TryGetMap(key, out VoronoiMapComponent map))
				{
					int totalMaps = 0;

					foreach (KeyValuePair<uint, VoronoiMapComponent> keyValuePair in voronoiMapComponents)
					{
						totalMaps++;
					}

					Log.LogMessage(
						"Map not found. Group: " + key.Group + " | TraversalType: " + key.TraversalType + " | Available maps: " + totalMaps);

					return;
				}

				uint nodeEntity = GraphUtility.SearchNearNode(gridGraphComponent, position.Position.X, position.Position.Y);

				if (nodeEntity == 0)
				{
					Log.LogMessage("SearchNearNode returned 0 for entity: " + entity);
					return;
				}

				if (!EcsManager.TryGetComponent(nodeEntity, out NodeIndexComponent nodeIndex))
				{
					Log.LogMessage("Missing NodeIndexComponent: " + nodeEntity);
					return;
				}

				int index = nodeIndex.Index;

				if (index < 0 || index >= map.Owners.Length)
				{
					Log.LogMessage("Index out of bounds: " + index);
					return;
				}

				uint owner = map.Owners[index];

				if (owner == uint.MaxValue)
				{
					return;
				}

				if (voronoiSeedComponents.TryGetValue(owner, out VoronoiSeedComponent seed))
				{
					if (!seed.Enabled)
					{
						return;
					}
				}

				bool requiresReservation = resourceSourceComponents.ContainsKey(owner) || constructionSiteComponents.ContainsKey(owner);

				fsm.transitionTransitionsFlag = requiresReservation ? TransitionsFlags.ToReserve : TransitionsFlags.ToPathing;

				movement.TargetId = owner;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			gridGraphComponents = null;
			voronoiMapComponents = null;
			voronoiRequestComponents = null;
			positionComponents = null;
			movementComponents = null;
			fsmComponents = null;
			voronoiSeedComponents = null;
			resourceSourceComponents = null;
			constructionSiteComponents = null;
		}

		public override void Dispose() { }

		private bool TryGetMap(VoronoiKey key, out VoronoiMapComponent result)
		{
			foreach (KeyValuePair<uint, VoronoiMapComponent> pair in voronoiMapComponents)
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