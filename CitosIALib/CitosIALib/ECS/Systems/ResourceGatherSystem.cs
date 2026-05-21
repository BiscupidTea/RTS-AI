using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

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

				GatherComponent gather = pair.Value;

				if (!resourceAmountComponents.TryGetValue(
					    gather.TargetResourceEntity,
					    out ResourceAmountComponent resourceAmount))
				{
					HandleResourceDepleted(fsm, gather, job);

					return;
				}

				float gatherTime = GetGatherTime(job.JobType);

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

				switch (job.JobType)
				{
					case JobType.ChopWood:
						HandleWood(inventory, gather, fsm);
						break;

					case JobType.MineGold:
						HandleGold(inventory, gather, fsm);
						break;

					case JobType.Fish:
						HandleFish(inventory, gather, fsm);
						break;
				}

				if (IsInventoryFull(job, inventory))
				{
					job.currentJobType = JobType.DepositResources;

					if (movementComponents.TryGetValue(entity, out MovementComponent<CoordinateType> movement))
					{
						movement.TargetId = job.TownCenter;
					}

					CleanupReservation(entity);

					fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
				}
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
					ResourceSlot slot = resource.Slots[i];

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
			reservation.SlotNodeId = 0;
		}

		private bool IsInventoryFull(JobComponent job, InventoryComponent inventory)
		{
			switch (job.JobType)
			{
				case JobType.ChopWood:
					return inventory.Wood >= inventory.MaxWood;

				case JobType.MineGold:
					return inventory.Gold >= inventory.MaxGold;

				case JobType.Fish:
					return inventory.Food >= inventory.MaxFood;
			}

			return false;
		}

		private void HandleWood(InventoryComponent inventory, GatherComponent gather, FSMComponent fsm)
		{
			inventory.Wood += 1;
			gather.GatheredSinceLastMeal += 1;

			if (gather.GatheredSinceLastMeal < 5)
			{
				return;
			}

			if (inventory.Food <= 0)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToStrike;
				return;
			}

			inventory.Food -= 1;
			gather.GatheredSinceLastMeal = 0;
		}

		private void HandleGold(InventoryComponent inventory, GatherComponent gather, FSMComponent fsm)
		{
			inventory.Gold += 1;
			gather.GatheredSinceLastMeal += 1;

			if (gather.GatheredSinceLastMeal < 3)
			{
				return;
			}

			if (inventory.Food <= 0)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToStrike;
				return;
			}

			inventory.Food -= 1;
			gather.GatheredSinceLastMeal = 0;
		}

		private void HandleFish(InventoryComponent inventory, GatherComponent gather, FSMComponent fsm)
		{
			inventory.Food += 1;
			gather.GatheredSinceLastMeal += 1;

			if (gather.GatheredSinceLastMeal < 3)
			{
				return;
			}

			if (inventory.Food <= 0)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToStrike;
				return;
			}

			inventory.Food -= 1;
			gather.GatheredSinceLastMeal = 0;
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

			job.currentJobType = job.JobType;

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
		}
	}
}