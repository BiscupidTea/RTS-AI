using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class VillagerDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, JobComponent> pair in jobComponents)
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					continue;
				}

				if (!inventoryComponents.TryGetValue(entity, out InventoryComponent inventory))
				{
					continue;
				}

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordinateType> movement))
				{
					continue;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				JobComponent job = pair.Value;

				if (IsInventoryFull(job, inventory) && fsm.currentBehaviour == Behaviours.CollectResources)
				{
					Log.LogMessage("InventoryFull: " + entity + " | " + job.JobType);
					job.currentJobType = JobType.DepositResources;
					movement.TargetId = job.TownCenter;
					fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
					continue;
				}

				if (IsInventoryFull(job, inventory) && fsm.currentBehaviour == Behaviours.Idle)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToDepositResources;
					continue;
				}

				if (fsm.currentBehaviour == Behaviours.Idle && fsm.transitionTransitionsFlag == TransitionsFlags.None &&
				    IsGatherJob(job.JobType) && IsGatherJob(job.currentJobType))
				{
					Log.LogMessage("GoGather: " + entity + " | " + job.JobType);
					fsm.transitionTransitionsFlag = TransitionsFlags.ToCollectResources;
					continue;
				}
			}
		}

		private bool IsGatherJob(JobType jobType)
		{
			switch (jobType)
			{
				case JobType.ChopWood:
				case JobType.MineGold:
				case JobType.Fish:
					return true;
			}

			return false;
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

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;
			jobComponents = null;
			inventoryComponents = null;
			movementComponents = null;
		}
	}
}