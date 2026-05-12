using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class ResourceReservationSystem<NodeT, CoordType> : ECSSystem
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private ConcurrentDictionary<uint, ResourceSourceComponent> resourceComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;

		private IGraph<NodeT> graph => ServiceProvider.Instance.GetService<IGraph<NodeT>>();

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			resourceComponents = EcsManager.GetComponents<ResourceSourceComponent>();
			movementComponents =  EcsManager.GetComponents<MovementComponent<CoordType>>();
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
				
				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> movement))
				{
					continue;
				}

				resourceComponents.TryGetValue(movement.TargetId, out ResourceSourceComponent resourceSource);
			}
		}

		public override void PostExecute(float deltaTime)
		{
			resourceComponents = null;
			fsmComponents = null;
		}
	}
}