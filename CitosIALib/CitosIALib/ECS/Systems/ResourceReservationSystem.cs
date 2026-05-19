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
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movements;

		private ConcurrentDictionary<uint, ResourceSourceComponent> resources;
		private ConcurrentDictionary<uint, ResourceReservationComponent> reservations;
		private ConcurrentDictionary<uint, NodeBlockedComponent> blockedNodes;

		private ConcurrentDictionary<uint, VoronoiSeedComponent> seeds;
		private ConcurrentDictionary<uint, VoronoiMapComponent> voronoiMaps;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypes;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			movements = EcsManager.GetComponents<MovementComponent<CoordType>>();

			resources = EcsManager.GetComponents<ResourceSourceComponent>();
			reservations = EcsManager.GetComponents<ResourceReservationComponent>();
			blockedNodes = EcsManager.GetComponents<NodeBlockedComponent>();

			seeds = EcsManager.GetComponents<VoronoiSeedComponent>();
			voronoiMaps = EcsManager.GetComponents<VoronoiMapComponent>();
			entityTypes = EcsManager.GetComponents<EntityTypeComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, MovementComponent<CoordType>> pair in movements)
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

				MovementComponent<CoordType> movement = pair.Value;

				uint resourceEntity = movement.TargetId;

				if (!resources.TryGetValue(resourceEntity, out ResourceSourceComponent resource))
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

					if (blockedNodes.TryGetValue(slot.NodeId, out NodeBlockedComponent blocked))
					{
						if (blocked.IsBlocked)
						{
							continue;
						}
					}

					slot.WorkerId = entity;

					resource.Slots[i] = slot;

					ResourceReservationComponent reservation;

					if (!reservations.TryGetValue(entity, out reservation))
					{
						reservation = new ResourceReservationComponent();
						EcsManager.AddComponent(entity, reservation);
					}

					reservation.ResourceId = resourceEntity;
					reservation.SlotNodeId = slot.NodeId;

					movement.TargetId = slot.NodeId;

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
						if (blockedNodes.TryGetValue(slot.NodeId, out NodeBlockedComponent blocked))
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
					if (seeds.TryGetValue(resourceEntity, out VoronoiSeedComponent seed))
					{
						if (seed.Enabled)
						{
							seed.Enabled = false;

							if (entityTypes.TryGetValue(resourceEntity, out EntityTypeComponent type))
							{
								VoronoiUtility.MarkSeedDirty(voronoiMaps, type.EntityType, resourceEntity);
							}
						}
					}
				}
				else
				{
					if (seeds.TryGetValue(resourceEntity, out VoronoiSeedComponent seed))
					{
						if (!seed.Enabled)
						{
							seed.Enabled = true;

							if (entityTypes.TryGetValue(resourceEntity, out EntityTypeComponent type))
							{
								VoronoiUtility.MarkSeedDirty(voronoiMaps, type.EntityType, resourceEntity);
							}
						}
					}
				}
			}
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;

			movements = null;

			resources = null;
			reservations = null;
			blockedNodes = null;

			seeds = null;
			voronoiMaps = null;
			entityTypes = null;
		}
	}
}