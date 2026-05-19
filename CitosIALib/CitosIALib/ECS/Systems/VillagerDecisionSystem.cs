using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public class VillagerDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, FSMComponent> fsms;
		private ConcurrentDictionary<uint, JobComponent> jobs;
		private ConcurrentDictionary<uint, InventoryComponent> inventories;
		private ConcurrentDictionary<uint, HungerComponent> hungers;
		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movements;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsms = EcsManager.GetComponents<FSMComponent>();
			jobs = EcsManager.GetComponents<JobComponent>();
			inventories = EcsManager.GetComponents<InventoryComponent>();
			hungers = EcsManager.GetComponents<HungerComponent>();
			movements = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, JobComponent> pair in jobs)
			{
				uint entity = pair.Key;

				if (!fsms.TryGetValue(entity, out FSMComponent fsm))
				{
					continue;
				}

				if (!inventories.TryGetValue(entity, out InventoryComponent inventory))
				{
					continue;
				}

				if (!hungers.TryGetValue(entity, out HungerComponent hunger))
				{
					continue;
				}

				if (!movements.TryGetValue(entity, out MovementComponent<CoordinateType> movement))
				{
					continue;
				}

				// JobComponent job = pair.Value;
				//
				// if (job.JobType == JobType.None)
				// {
				// 	fsm.currentBehaviour = Behaviours.Idle;
				// 	fsm.transitionTransitionsFlag = TransitionsFlags.None;
				// 	continue;
				// }
				//
				// if (NeedFood(hunger, inventory))
				// {
				// 	fsm.currentBehaviour = Behaviours.Eat;
				// 	fsm.transitionTransitionsFlag = TransitionsFlags.None;
				// 	continue;
				// }
				//
				// if (IsInventoryFull(job, inventory))
				// {
				// 	fsm.currentBehaviour = Behaviours.Idle;
				// 	job.JobType = JobType.DepositResources;
				// 	continue;
				// }
			}
		}

		private void HandleIdle(FSMComponent fsm, JobComponent jobComponent, MovementComponent<CoordinateType> movement)
		{
			if (jobComponent.currentJobType == JobType.DepositResources)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToMove;
				movement.TargetId = jobComponent.TownCenter;
			}
			else
			{
				fsm.currentBehaviour = Behaviours.Search;
				jobComponent.currentJobType = jobComponent.JobType;
			}
		}
		
		private bool NeedFood(HungerComponent hunger, InventoryComponent inventory)
		{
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
			fsms = null;
			jobs = null;
			inventories = null;
			hungers = null;
			movements = null;
		}
	}
}