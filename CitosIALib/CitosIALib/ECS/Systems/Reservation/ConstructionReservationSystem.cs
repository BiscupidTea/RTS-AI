using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class ConstructionReservationSystem<CoordType> : ECSSystem
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, BuilderComponent> builderComponents;

		private ConcurrentDictionary<uint, ConstructionSiteComponent> constructionSiteComponents;
		private ConcurrentDictionary<uint, ConstructionReservationComponent> reservationComponents;
		private ConcurrentDictionary<uint, NodeBlockedComponent> nodeBlockedComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			builderComponents = EcsManager.GetComponents<BuilderComponent>();

			constructionSiteComponents = EcsManager.GetComponents<ConstructionSiteComponent>();
			reservationComponents = EcsManager.GetComponents<ConstructionReservationComponent>();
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

				if (!builderComponents.TryGetValue(entity, out BuilderComponent builder))
				{
					return;
				}

				MovementComponent<CoordType> movement = pair.Value;

				uint constructionSiteEntity = movement.TargetId;

				if (!constructionSiteComponents.TryGetValue(constructionSiteEntity, out ConstructionSiteComponent site))
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
					return;
				}

				bool reserved = false;

				lock (site)
				{
					for (int i = 0; i < site.Slots.Length; i++)
					{
						ReservationSlot slot = site.Slots[i];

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

						site.Slots[i] = slot;

						ConstructionReservationComponent reservation;

						if (!reservationComponents.TryGetValue(entity, out reservation))
						{
							reservation = new ConstructionReservationComponent();

							EcsManager.AddComponent(entity, reservation);
						}

						reservation.ConstructionSiteId = constructionSiteEntity;

						builder.TargetConstructionSite = constructionSiteEntity;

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
			builderComponents = null;

			constructionSiteComponents = null;
			reservationComponents = null;
			nodeBlockedComponents = null;
		}
		
		public override void Dispose()
		{
		}
	}
}