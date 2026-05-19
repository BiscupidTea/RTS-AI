using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class ResourceGatherSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, GatherComponent> gatherComponents;
		private ConcurrentDictionary<uint, ResourceAmountComponent> resourceAmountComponents;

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
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, GatherComponent> pair in gatherComponents)
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					continue;
				}

				if (!jobComponents.TryGetValue(entity, out JobComponent job))
				{
					continue;
				}

				if (!inventoryComponents.TryGetValue(entity, out InventoryComponent inventory))
				{
					continue;
				}

				if (fsm.currentBehaviour != Behaviours.CollectResources)
				{
					continue;
				}

				GatherComponent gather = pair.Value;

				if (!resourceAmountComponents.TryGetValue(gather.TargetResourceEntity, out ResourceAmountComponent resourceAmount))
				{
					HandleResourceDepleted(fsm, gather, job);
					continue;
				}

				float gatherTime = GetGatherTime(job.JobType);

				gather.GatherTimer += deltaTime;

				if (gather.GatherTimer < gatherTime)
				{
					continue;
				}

				gather.GatherTimer -= gatherTime;

				if (!TryExtractResource(resourceAmount, 1))
				{
					HandleResourceDepleted(fsm, gather, job);
					DestroyResourceIfNeeded(gather.TargetResourceEntity, resourceAmount);
					continue;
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

				DestroyResourceIfNeeded(gather.TargetResourceEntity, resourceAmount);
			}
		}

		private void HandleWood(InventoryComponent inventory, GatherComponent gather, FSMComponent fsm)
		{
			inventory.Wood += 1;
			Log.LogMessage("Current Wood: " + inventory.Wood);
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
			Log.LogMessage("Current Gold: " + inventory.Gold);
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
			Log.LogMessage("Current Food: " + inventory.Food);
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

		private void DestroyResourceIfNeeded(uint resourceEntity, ResourceAmountComponent resourceAmount)
		{
			if (resourceAmount.Infinite)
			{
				return;
			}

			if (resourceAmount.CurrentAmount > 0)
			{
				return;
			}

			EcsManager.DestroyEntity(resourceEntity);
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
		}
	}
}