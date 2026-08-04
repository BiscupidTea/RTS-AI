using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class CaravanDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, CaravanComponent> caravanComponents;

		private ConcurrentDictionary<uint, DeliveryRequestComponent> deliveryRequests;

		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;

		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		private ConcurrentDictionary<uint, TransferResourcesComponent> transferResourcesComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			caravanComponents = EcsManager.GetComponents<CaravanComponent>();

			deliveryRequests = EcsManager.GetComponents<DeliveryRequestComponent>();

			jobComponents = EcsManager.GetComponents<JobComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();

			transferResourcesComponents = EcsManager.GetComponents<TransferResourcesComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(caravanComponents, pair =>
			{
				uint entity = pair.Key;
				CaravanComponent caravan = pair.Value;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (!jobComponents.TryGetValue(entity, out JobComponent job))
				{
					return;
				}

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordinateType> movement))
				{
					return;
				}

				if (!transferResourcesComponents.TryGetValue(entity, out TransferResourcesComponent transfer))
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Idle && fsm.currentBehaviour != Behaviours.Broken)
				{
					return;
				}

				switch (job.CurrentAction)
				{
					case JobType.PickUpResources:
						ProcessPickup(entity, caravan, job, movement, fsm, transfer);
						break;

					case JobType.DropOffResources:
						ProcessDropOff(entity, caravan, job, movement, fsm, transfer);
						break;
					
					case JobType.Refuge:
						return;
				}
			});
		}

		private void ProcessPickup(uint entity, CaravanComponent caravan, JobComponent job, MovementComponent<CoordinateType> movement,
			FSMComponent fsm, TransferResourcesComponent transfer)
		{
			if (!EcsManager.TryGetComponent(caravan.CurrentRequestEntity, out DeliveryRequestComponent request))
			{
				return;
			}

			if (transfer.Completed)
			{
				transfer.Completed = false;
				job.CurrentAction = JobType.DropOffResources;
				movement.TargetId = request.RequesterEntity;
				fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
				return;
			}

			if (!IsNear(entity, job.TownCenter))
			{
				return;
			}

			StartPickupTransfer(entity, job, request, fsm, transfer);
		}

		private void ProcessDropOff(uint entity, CaravanComponent caravan, JobComponent job, MovementComponent<CoordinateType> movement,
			FSMComponent fsm, TransferResourcesComponent transfer)
		{
			if (!EcsManager.TryGetComponent(caravan.CurrentRequestEntity, out DeliveryRequestComponent request))
			{
				return;
			}

			if (transfer.Completed)
			{
				transfer.Completed = false;
				job.CurrentAction = JobType.None;
				caravan.CurrentRequestEntity = 0;
				movement.TargetId = job.TownCenter;
				fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
				return;
			}

			if (!IsNear(entity, request.RequesterEntity))
			{
				return;
			}

			StartDropOffTransfer(entity, request, fsm, transfer);
		}

		private void StartPickupTransfer(uint entity, JobComponent job, DeliveryRequestComponent request, FSMComponent fsm,
			TransferResourcesComponent transfer)
		{
			transfer.Mode = ResourceTransferMode.Withdraw;

			transfer.SourceInventoryEntity = entity;
			transfer.TargetInventoryEntity = job.TownCenter;

			transfer.ResourceType = request.ResourceType;
			transfer.Amount = request.Amount;

			transfer.Completed = false;
			fsm.transitionTransitionsFlag = TransitionsFlags.ToTransferResources;
		}

		private void StartDropOffTransfer(uint entity, DeliveryRequestComponent request, FSMComponent fsm, TransferResourcesComponent transfer)
		{
			transfer.Mode = ResourceTransferMode.Transfer;

			transfer.SourceInventoryEntity = entity;
			transfer.TargetInventoryEntity = request.RequesterEntity;

			transfer.ResourceType = request.ResourceType;
			transfer.Amount = request.Amount;

			transfer.Completed = false;
			fsm.transitionTransitionsFlag = TransitionsFlags.ToTransferResources;
		}

		private bool IsNear(uint entityA, uint entityB)
		{
			if (!positionComponents.TryGetValue(entityA, out PositionComponent<CoordinateType> positionA))
			{
				return false;
			}

			if (!positionComponents.TryGetValue(entityB, out PositionComponent<CoordinateType> positionB))
			{
				return false;
			}

			float distance = positionA.Position.DistanceTo(positionB.Position);

			return distance <= 1f;
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;

			caravanComponents = null;

			deliveryRequests = null;

			jobComponents = null;
			inventoryComponents = null;

			movementComponents = null;
			positionComponents = null;

			transferResourcesComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}