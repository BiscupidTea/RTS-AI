using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class ResourceReservationSystem<CoordType> : ECSSystem
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private ConcurrentDictionary<uint, ResourceSourceComponent> resourceComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, VoronoiRequestComponent> voronoiComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			resourceComponents = EcsManager.GetComponents<ResourceSourceComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			voronoiComponents = EcsManager.GetComponents<VoronoiRequestComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, FSMComponent> pair in fsmComponents)
			{
				uint entity = pair.Key;

				if (pair.Value.currentBehaviour != Behaviours.Reserving)
				{
					continue;
				}

				// if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> movement))
				// {
				// 	continue;
				// }
				//
				// if (!voronoiComponents.TryGetValue(entity, out VoronoiRequestComponent voronoi))
				// {
				// 	continue;
				// }
				//
				// uint seedId = movement.TargetId;
				//
				// if (!resourceComponents.TryGetValue(seedId, out ResourceSourceComponent resourceSource))
				// {
				// 	continue;
				// }
				//
				// if (!resourceSource.NorthSlotOccupied)
				// {
				// 	movement.TargetId = resourceSource.NorthSlotId;
				// 	resourceSource.NorthSlotOccupied = true;
				// }
				// else if (!resourceSource.SouthSlotOccupied)
				// {
				// 	movement.TargetId = resourceSource.SouthSlotId;
				// 	resourceSource.SouthSlotOccupied = true;
				// }
				// else if (!resourceSource.EastSlotOccupied)
				// {
				// 	movement.TargetId = resourceSource.EastSlotId;
				// 	resourceSource.EastSlotOccupied = true;
				// }
				// else if (!resourceSource.WestSlotOccupied)
				// {
				// 	movement.TargetId = resourceSource.WestSlotId;
				// 	resourceSource.WestSlotOccupied = true;
				// }
				//
				// if (resourceSource.EastSlotOccupied && resourceSource.WestSlotOccupied && resourceSource.NorthSlotOccupied &&
				//     resourceSource.SouthSlotOccupied)
				// {
				// 	VoronoiKey key = new VoronoiKey
				// 	{
				// 		TraversalType = movement.TraversalType,
				// 		EntityType = voronoi.TargetEntityType,
				// 		NodeType = voronoi.TargetNodeType,
				// 		SearchEntity = voronoi.SearchEntity
				// 	};
				//
				// 	if (voronoiRegistry.TryGetVoronoi(key, out Voronoi<NodeT, CoordType> currentVoronoi))
				// 	{
				// 		currentVoronoi.SetSeedEnabled(seedId, false);
				// 	}
				// }
				
				pair.Value.transitionTransitionsFlag = TransitionsFlags.ToMove;
			}
		}

		public override void PostExecute(float deltaTime)
		{
			resourceComponents = null;
			fsmComponents = null;
			movementComponents = null;
			voronoiComponents = null;
		}
	}
}