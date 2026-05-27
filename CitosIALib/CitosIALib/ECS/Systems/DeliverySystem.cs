using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class DeliverySystem : ECSSystem
	{
		private ConcurrentDictionary<uint, DeliveryRequestComponent> deliveryRequests;

		private ConcurrentDictionary<uint, CaravanComponent> caravanComponents;
		private ConcurrentDictionary<uint, JobComponent> jobComponents;

		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			deliveryRequests = EcsManager.GetComponents<DeliveryRequestComponent>();

			caravanComponents = EcsManager.GetComponents<CaravanComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, DeliveryRequestComponent> pair in deliveryRequests)
			{
				uint requestEntity = pair.Key;
				DeliveryRequestComponent request = pair.Value;

				if (request.Completed)
				{
					if (!EcsManager.HasComponent<DestroyComponent>(requestEntity))
					{
						DestroyComponent destroyComponent = new DestroyComponent();
						EcsManager.AddComponent(requestEntity, destroyComponent);
					}

					continue;
				}

				if (request.Reserved)
				{
					continue;
				}

				foreach (KeyValuePair<uint, CaravanComponent> caravanPair in caravanComponents)
				{
					uint caravanEntity = caravanPair.Key;

					if (!jobComponents.TryGetValue(caravanEntity, out JobComponent job))
					{
						continue;
					}

					if (!movementComponents.TryGetValue(caravanEntity, out MovementComponent<CoordinateType> movement))
					{
						continue;
					}

					if (!fsmComponents.TryGetValue(caravanEntity, out FSMComponent fsm))
					{
						continue;
					}

					CaravanComponent caravan = caravanPair.Value;

					lock (caravan)
					{
						if (caravan.CurrentRequestEntity != 0)
						{
							continue;
						}

						if (fsm.currentBehaviour != Behaviours.Idle)
						{
							continue;
						}

						caravan.CurrentRequestEntity = requestEntity;

						request.Reserved = true;

						job.CurrentAction = JobType.PickUpResources;

						fsm.currentBehaviour = Behaviours.Pathing;

						movement.TargetId = job.TownCenter;

						Log.LogMessage($"Delivery assigned. Request: {requestEntity} Caravan: {caravanEntity}");

						break;
					}
				}
			}
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;
			deliveryRequests = null;

			caravanComponents = null;
			jobComponents = null;

			movementComponents = null;
		}
	}
}