using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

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
			CleanupCompletedRequests();

			foreach (KeyValuePair<uint, CaravanComponent> caravanPair in caravanComponents)
			{
				uint caravanEntity = caravanPair.Key;
				CaravanComponent caravan = caravanPair.Value;

				if (caravan.CurrentRequestEntity != 0)
				{
					continue;
				}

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

				if (fsm.currentBehaviour != Behaviours.Idle)
				{
					continue;
				}

				if (!TryGetAvailableRequest( out uint requestEntity, out DeliveryRequestComponent request))
				{
					continue;
				}

				request.Reserved = true;

				caravan.CurrentRequestEntity = requestEntity;

				job.CurrentAction = JobType.PickUpResources;

				movement.TargetId = job.TownCenter;

				fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
			}
		}

		private bool TryGetAvailableRequest(out uint requestEntity, out DeliveryRequestComponent request)
		{
			foreach (KeyValuePair<uint, DeliveryRequestComponent> pair in deliveryRequests)
			{
				requestEntity = pair.Key;
				request = pair.Value;

				if (request.Completed)
				{
					continue;
				}

				if (request.Reserved)
				{
					continue;
				}

				return true;
			}

			requestEntity = 0;
			request = null;

			return false;
		}

		private void CleanupCompletedRequests()
		{
			foreach (KeyValuePair<uint, DeliveryRequestComponent> pair in deliveryRequests)
			{
				uint requestEntity = pair.Key;
				DeliveryRequestComponent request = pair.Value;

				if (!request.Completed)
				{
					continue;
				}

				if (EcsManager.HasComponent<DestroyComponent>(requestEntity))
				{
					continue;
				}

				DestroyComponent destroyComponent = new DestroyComponent();
				EcsManager.AddComponent(requestEntity, destroyComponent);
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

		public override void Dispose()
		{
		}
	}
}