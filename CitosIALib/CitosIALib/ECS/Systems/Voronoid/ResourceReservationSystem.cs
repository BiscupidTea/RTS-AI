using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public class ResourceReservationSystem<CoordType> : ECSSystem
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, GatherComponent> gatherComponents;

		private ConcurrentDictionary<uint, ResourceSourceComponent> resourceSourceComponents;
		private ConcurrentDictionary<uint, ResourceReservationComponent> resourceReservationComponents;
		private ConcurrentDictionary<uint, NodeBlockedComponent> nodeBlockedComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			gatherComponents = EcsManager.GetComponents<GatherComponent>();

			resourceSourceComponents = EcsManager.GetComponents<ResourceSourceComponent>();
			resourceReservationComponents = EcsManager.GetComponents<ResourceReservationComponent>();
			nodeBlockedComponents = EcsManager.GetComponents<NodeBlockedComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(movementComponents, pair =>
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Reserve)
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (!gatherComponents.TryGetValue(entity, out GatherComponent gather))
				{
					return;
				}

				MovementComponent<CoordType> movement = pair.Value;

				uint resourceEntity = movement.TargetId;

				if (!resourceSourceComponents.TryGetValue(resourceEntity, out ResourceSourceComponent resource))
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
					return;
				}

				bool reserved = false;

				lock (resource)
				{
					for (int i = 0; i < resource.Slots.Length; i++)
					{
						ResourceSlot slot = resource.Slots[i];

						if (slot.WorkerId != 0)
						{
							continue;
						}

						if (nodeBlockedComponents.TryGetValue(slot.NodeId, out NodeBlockedComponent blocked))
						{
							if (blocked.IsBlocked)
							{
								continue;
							}
						}

						slot.WorkerId = entity;

						resource.Slots[i] = slot;

						ResourceReservationComponent reservation;

						if (!resourceReservationComponents.TryGetValue(entity, out reservation))
						{
							reservation = new ResourceReservationComponent();

							EcsManager.AddComponent(entity, reservation);
						}

						reservation.ResourceId = resourceEntity;
						reservation.SlotNodeId = slot.NodeId;

						gather.TargetResourceEntity = resourceEntity;

						movement.TargetId = slot.NodeId;

						fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;

						reserved = true;

						break;
					}
				}

				if (!reserved)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
				}
			});
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;

			movementComponents = null;
			gatherComponents = null;

			resourceSourceComponents = null;
			resourceReservationComponents = null;
			nodeBlockedComponents = null;
		}
	}
}