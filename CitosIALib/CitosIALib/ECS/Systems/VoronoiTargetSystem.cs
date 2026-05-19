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
		private ConcurrentDictionary<uint, GridGraphComponent> gridGraphComponents;
		private ConcurrentDictionary<uint, VoronoiMapComponent> voronoiMapComponents;
		private ConcurrentDictionary<uint, VoronoiSeedComponent> voronoiSeedComponents;
		private ConcurrentDictionary<uint, ResourceSourceComponent> resourceSourceComponents;

		private ConcurrentDictionary<uint, VoronoiRequestComponent> voronoiRequestComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;

		private GridGraphComponent gridGraphComponent;

		public override void Initialize()
		{
		}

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
			foreach (KeyValuePair<uint, VoronoiRequestComponent> pair in voronoiRequestComponents)
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					continue;
				}

				if (fsm.currentBehaviour != Behaviours.Search || fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> position))
				{
					continue;
				}

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> movement))
				{
					continue;
				}

				if (gridGraphComponent == null)
				{
					Log.LogMessage("Graph is NULL");
					return;
				}

				VoronoiRequestComponent request = pair.Value;

				if (request == null)
				{
					Log.LogMessage("Request is NULL for entity: " + entity);
					continue;
				}

				VoronoiKey key = new VoronoiKey
				{
					TraversalType = request.TraversalType,
					TargetEntityType = request.TargetEntityType,
				};

				if (voronoiMapComponents == null)
				{
					Log.LogMessage("voronoiMaps dictionary is NULL");
					continue;
				}

				if (!TryGetMap(key, out VoronoiMapComponent map))
				{
					Log.LogMessage("Map not found: " + key.TargetEntityType.ToString());
					continue;
				}

				uint nodeEntity = GraphUtility.SearchNearNode(gridGraphComponent, position.Position.X, position.Position.Y);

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

				if (voronoiSeedComponents.TryGetValue(owner, out VoronoiSeedComponent seed))
				{
					if (!seed.Enabled)
					{
						continue;
					}
				}

				if (resourceSourceComponents.TryGetValue(owner, out ResourceSourceComponent resource))
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToReserve;
				}
				else
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
				}

				movement.TargetId = owner;
			}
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
		}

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