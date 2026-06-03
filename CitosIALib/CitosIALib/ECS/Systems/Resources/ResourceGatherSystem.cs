using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class ResourceGatherSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, GatherComponent> gatherComponents;
		private ConcurrentDictionary<uint, ResourceAmountComponent> resourceAmountComponents;

		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;

		private ConcurrentDictionary<uint, ResourceReservationComponent> resourceReservationComponents;
		private ConcurrentDictionary<uint, ResourceSourceComponent> resourceSourceComponents;
		private ConcurrentDictionary<uint, TransferResourcesComponent> transferResourcesComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			gatherComponents = EcsManager.GetComponents<GatherComponent>();
			resourceAmountComponents = EcsManager.GetComponents<ResourceAmountComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();

			resourceReservationComponents = EcsManager.GetComponents<ResourceReservationComponent>();
			resourceSourceComponents = EcsManager.GetComponents<ResourceSourceComponent>();
			transferResourcesComponents = EcsManager.GetComponents<TransferResourcesComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(gatherComponents, pair =>
			{
				uint entity = pair.Key;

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

				if (fsm.currentBehaviour != Behaviours.CollectResources)
				{
					return;
				}

				if (IsInventoryFull(job, inventory))
				{
					job.CurrentAction = JobType.DepositResources;

					if (movementComponents.TryGetValue(entity, out MovementComponent<CoordinateType> movement))
					{
						movement.TargetId = job.TownCenter;
					}

					if (transferResourcesComponents.TryGetValue(entity, out TransferResourcesComponent transfer))
					{
						transfer.SourceInventoryEntity = entity;
						transfer.TargetInventoryEntity = job.TownCenter;
						transfer.Completed = false;
						transfer.TransferAll = true;
						transfer.Mode = ResourceTransferMode.Transfer;

						switch (job.Profession)
						{
							case JobType.ChopWood:
								transfer.ResourceType = ResourceType.Wood;
								break;

							case JobType.MineGold:
								transfer.ResourceType = ResourceType.Gold;
								break;

							case JobType.Fish:
								transfer.ResourceType = ResourceType.Food;
								break;
						}
					}

					CleanupReservation(entity);

					fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
				}

				GatherComponent gather = pair.Value;
				if (!resourceAmountComponents.TryGetValue(gather.TargetResourceEntity, out ResourceAmountComponent resourceAmount))
				{
					HandleResourceDepleted(fsm, gather, job);

					return;
				}

				float gatherTime = GetGatherTime(job.Profession);

				gather.GatherTimer += deltaTime;

				if (gather.GatherTimer < gatherTime)
				{
					return;
				}

				gather.GatherTimer -= gatherTime;

				bool extracted;

				lock (resourceAmount)
				{
					extracted = TryExtractResource(resourceAmount, 1);
				}

				if (!extracted)
				{
					HandleResourceDepleted(fsm, gather, job);

					return;
				}

				HandleResource(job.Profession, inventory, gather, fsm, entity);
			});
		}

		private void CleanupReservation(uint entity)
		{
			if (!resourceReservationComponents.TryGetValue(entity, out ResourceReservationComponent reservation))
			{
				return;
			}

			uint resourceEntity = reservation.ResourceId;

			if (resourceSourceComponents.TryGetValue(resourceEntity, out ResourceSourceComponent resource))
			{
				for (int i = 0; i < resource.Slots.Length; i++)
				{
					ReservationSlot slot = resource.Slots[i];

					if (slot.WorkerId != entity)
					{
						continue;
					}

					slot.WorkerId = 0;

					resource.Slots[i] = slot;

					break;
				}
			}

			if (gatherComponents.TryGetValue(entity, out GatherComponent gather))
			{
				gather.ReservedSlotNode = 0;
			}

			reservation.ResourceId = 0;
		}

		private bool IsInventoryFull(JobComponent job, InventoryComponent inventory)
		{
			ResourceType resourceType = ResourceType.Wood;

			switch (job.Profession)
			{
				case JobType.ChopWood:
					resourceType = ResourceType.Wood;
					break;

				case JobType.MineGold:
					resourceType = ResourceType.Gold;
					break;

				case JobType.Fish:
					resourceType = ResourceType.Food;
					break;
			}

			int current = InventoryTransferUtility.GetCurrentAmount(inventory, resourceType);
			int max = InventoryTransferUtility.GetMaxAmount(inventory, resourceType);
			return current >= max;
		}

		private void HandleResource(JobType jobType, InventoryComponent inventory, GatherComponent gather, FSMComponent fsm, uint entityId)
		{
			ResourceType resourceType = ResourceType.Wood;
			int totalGatheredSinceLastMeal = 0;

			switch (jobType)
			{
				case JobType.ChopWood:
					resourceType = ResourceType.Wood;
					totalGatheredSinceLastMeal = 5;
					break;

				case JobType.MineGold:
					resourceType = ResourceType.Gold;
					totalGatheredSinceLastMeal = 3;
					break;

				case JobType.Fish:
					resourceType = ResourceType.Food;
					totalGatheredSinceLastMeal = 3;
					break;
			}

			InventoryTransferUtility.AddResource(inventory, resourceType, 1);
			gather.GatheredSinceLastMeal += 1;

			if (gather.GatheredSinceLastMeal < totalGatheredSinceLastMeal)
			{
				return;
			}

			if (inventory.Food <= 0)
			{
				StartStrike(fsm, inventory, entityId);
				return;
			}

			inventory.Food -= 1;

			gather.GatheredSinceLastMeal = 0;
		}

		private void StartStrike(FSMComponent fsm, InventoryComponent inventory, uint entity)
		{
			fsm.transitionTransitionsFlag = TransitionsFlags.ToStrike;

			uint requestEntity = EcsManager.CreateEntity();
			DeliveryRequestComponent request = new DeliveryRequestComponent();
			request.RequesterEntity = entity;

			request.ResourceType = ResourceType.Food;
			request.Amount = inventory.MaxFood;
			
			request.Reserved = false;
			request.Completed = false;
			EcsManager.AddComponent(requestEntity, request);
		}

		private bool TryExtractResource(ResourceAmountComponent resourceAmount, int amount)
		{
			if (resourceAmount.Infinite)
			{
				return true;
			}

			if (resourceAmount.CurrentAmount < amount)
			{
				return false;
			}

			resourceAmount.CurrentAmount -= amount;

			return true;
		}

		private void HandleResourceDepleted(FSMComponent fsm, GatherComponent gather, JobComponent job)
		{
			gather.TargetResourceEntity = 0;
			gather.ReservedSlotNode = 0;
			gather.GatherTimer = 0f;

			job.CurrentAction = job.Profession;

			fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
		}

		private float GetGatherTime(JobType jobType)
		{
			switch (jobType)
			{
				case JobType.ChopWood:
					return 1f;

				case JobType.MineGold:
					return 1f;

				case JobType.Fish:
					return 3f;
			}

			return 1f;
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;
			jobComponents = null;
			inventoryComponents = null;
			gatherComponents = null;
			resourceAmountComponents = null;
			movementComponents = null;
			resourceReservationComponents = null;
			resourceSourceComponents = null;
			transferResourcesComponents = null;
		}
		
		public override void Dispose()
		{
		}
	}
}