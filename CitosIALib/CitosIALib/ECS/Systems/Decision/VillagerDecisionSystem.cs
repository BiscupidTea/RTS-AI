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
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, GatherComponent> gatherComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			gatherComponents = EcsManager.GetComponents<GatherComponent>();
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

				if (!gatherComponents.TryGetValue(entity, out GatherComponent gather))
				{
					continue;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				JobComponent job = pair.Value;

				if (fsm.currentBehaviour == Behaviours.Strike && inventory.Food > 0)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
				}

				if (fsm.currentBehaviour == Behaviours.Idle && (job.currentJobType == JobType.DepositResources || IsGatherJob(job.currentJobType)))
				{
					uint targetId = job.currentJobType == JobType.DepositResources
						? job.TownCenter
						: gather.TargetResourceEntity;

					if (!positionComponents.TryGetValue(targetId, out PositionComponent<CoordinateType> objectivePosition))
					{
						Log.LogMessage("Not find position for target");
						continue;
					}

					if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> entityPosition))
					{
						Log.LogMessage("Not find position for Entity");
						continue;
					}

					float distance = entityPosition.Position.DistanceTo(objectivePosition.Position);

					if (distance <= 1f)
					{
						fsm.transitionTransitionsFlag = job.currentJobType == JobType.DepositResources
							? TransitionsFlags.ToDepositResources
							: TransitionsFlags.ToCollectResources;
					}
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

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;
			jobComponents = null;
			inventoryComponents = null;
			movementComponents = null;
			positionComponents = null;
			gatherComponents = null;
		}
	}
}