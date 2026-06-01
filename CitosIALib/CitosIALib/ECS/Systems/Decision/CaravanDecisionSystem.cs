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

				if (!inventoryComponents.TryGetValue(entity, out InventoryComponent inventory))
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

				if (fsm.currentBehaviour == Behaviours.Idle &&
				    (job.CurrentAction == JobType.PickUpResources || job.CurrentAction == JobType.DropOffResources))
				{
					if (!EcsManager.TryGetComponent(caravan.CurrentRequestEntity, out DeliveryRequestComponent deliveryRequest))
					{
						Log.LogMessage("Invalid request entity target");
						return;
					}

					uint entityInventory = 0;

					if (job.CurrentAction == JobType.PickUpResources)
					{
						entityInventory = job.TownCenter;
						transfer.Mode = ResourceTransferMode.Withdraw;
					}
					else if (job.CurrentAction == JobType.DropOffResources)
					{
						entityInventory = deliveryRequest.RequesterEntity;
						transfer.Mode = ResourceTransferMode.Transfer;
					}

					transfer.SourceInventoryEntity = entity;
					transfer.TargetInventoryEntity = entityInventory;

					if (IsNear(entity, entityInventory))
					{
						transfer.SourceInventoryEntity = entity;
						transfer.TargetInventoryEntity = entityInventory;

						transfer.ResourceType = deliveryRequest.ResourceType;
						transfer.Amount = deliveryRequest.Amount;

						transfer.Completed = false;

						fsm.transitionTransitionsFlag = TransitionsFlags.ToTransferResources;
					}
				}

				if (fsm.currentBehaviour == Behaviours.Idle &&
				    job.CurrentAction == JobType.PickUpResources)
				{
					if (!EcsManager.TryGetComponent(caravan.CurrentRequestEntity, out DeliveryRequestComponent deliveryRequest))
					{
						return;
					}

					int currentAmount = InventoryTransferUtility.GetCurrentAmount(inventory, deliveryRequest.ResourceType);

					if (currentAmount >= deliveryRequest.Amount)
					{
						job.CurrentAction = JobType.DropOffResources;
						movement.TargetId = deliveryRequest.RequesterEntity;
						fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
					}
				}

				if (fsm.currentBehaviour == Behaviours.Idle &&
				    job.CurrentAction == JobType.DropOffResources)
				{
					if (!EcsManager.TryGetComponent(caravan.CurrentRequestEntity, out DeliveryRequestComponent deliveryRequest))
					{
						return;
					}

					int currentAmount = InventoryTransferUtility.GetCurrentAmount(inventory, deliveryRequest.ResourceType);

					if (currentAmount <= 0)
					{
						job.CurrentAction = JobType.None;
						caravan.CurrentRequestEntity = 0;
						movement.TargetId = job.TownCenter;
						fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
					}
				}
			});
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