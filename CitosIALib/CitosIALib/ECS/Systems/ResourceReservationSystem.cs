using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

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

		private ConcurrentDictionary<uint, VoronoiSeedComponent> voronoiSeedComponents;
		private ConcurrentDictionary<uint, VoronoiMapComponent> voronoiMapComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;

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

			voronoiSeedComponents = EcsManager.GetComponents<VoronoiSeedComponent>();
			voronoiMapComponents = EcsManager.GetComponents<VoronoiMapComponent>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, MovementComponent<CoordType>> pair in movementComponents)
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					continue;
				}

				if (fsm.currentBehaviour != Behaviours.Reserve || fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				if (!gatherComponents.TryGetValue(entity, out GatherComponent gather))
				{
					continue;
				}
				
				MovementComponent<CoordType> movement = pair.Value;

				uint resourceEntity = movement.TargetId;

				if (!resourceSourceComponents.TryGetValue(resourceEntity, out ResourceSourceComponent resource))
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
					continue;
				}

				bool reserved = false;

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

					movement.TargetId = slot.NodeId;
					gather.TargetResourceEntity = resourceEntity;

					fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;

					reserved = true;

					break;
				}

				if (!reserved)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
					continue;
				}

				bool hasFreeSlot = false;

				for (int i = 0; i < resource.Slots.Length; i++)
				{
					ResourceSlot slot = resource.Slots[i];

					if (slot.WorkerId == 0)
					{
						if (nodeBlockedComponents.TryGetValue(slot.NodeId, out NodeBlockedComponent blocked))
						{
							if (blocked.IsBlocked)
							{
								continue;
							}
						}

						hasFreeSlot = true;
						break;
					}
				}

				if (!hasFreeSlot)
				{
					if (voronoiSeedComponents.TryGetValue(resourceEntity, out VoronoiSeedComponent seed))
					{
						if (seed.Enabled)
						{
							seed.Enabled = false;

							if (entityTypeComponents.TryGetValue(resourceEntity, out EntityTypeComponent type))
							{
								VoronoiUtility.MarkSeedDirty(voronoiMapComponents, type.EntityType, resourceEntity);
							}
						}
					}
				}
				else
				{
					if (voronoiSeedComponents.TryGetValue(resourceEntity, out VoronoiSeedComponent seed))
					{
						if (!seed.Enabled)
						{
							seed.Enabled = true;

							if (entityTypeComponents.TryGetValue(resourceEntity, out EntityTypeComponent type))
							{
								VoronoiUtility.MarkSeedDirty(voronoiMapComponents, type.EntityType, resourceEntity);
							}
						}
					}
				}
			}
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;

			movementComponents = null;
			gatherComponents =  null;

			resourceSourceComponents = null;
			resourceReservationComponents = null;
			nodeBlockedComponents = null;

			voronoiSeedComponents = null;
			voronoiMapComponents = null;
			entityTypeComponents = null;
		}
	}
}