using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class DepositResourcesSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, FSMComponent> fsmComponents;
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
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

				if (fsm.currentBehaviour != Behaviours.DepositResources)
				{
					continue;
				}

				if (!inventoryComponents.TryGetValue(entity, out InventoryComponent inventory))
				{
					continue;
				}

				JobComponent job = pair.Value;

				if (!inventoryComponents.TryGetValue(job.TownCenter, out InventoryComponent townInventory))
				{
					continue;
				}

				switch (job.JobType)
				{
					case JobType.ChopWood:
						townInventory.Wood += inventory.Wood;
						inventory.Wood = 0;
						break;
					case JobType.MineGold:
						townInventory.Gold += inventory.Gold;
						inventory.Gold = 0;
						break;
					case JobType.Fish:
						townInventory.Food += inventory.Food;
						inventory.Food = 0;
						break;
				}

				job.currentJobType = job.JobType;
				fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
			}
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;
			jobComponents = null;
			inventoryComponents = null;
		}
	}
}