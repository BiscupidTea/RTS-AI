using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class VillagerDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, VoronoiRequestComponent> voronoiRequestComponents;
		
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		
		private ConcurrentDictionary<uint, GatherComponent> gatherComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, TransferResourcesComponent> transferResourcesComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			voronoiRequestComponents =  EcsManager.GetComponents<VoronoiRequestComponent>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			gatherComponents = EcsManager.GetComponents<GatherComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			transferResourcesComponents = EcsManager.GetComponents<TransferResourcesComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityTypeComponents, pair =>
			{
				uint entity = pair.Key;

				if (pair.Value.EntityType != EntityType.Villager)
				{
					return;
				}

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (!jobComponents.TryGetValue(entity, out JobComponent job))
				{
					return;
				}

				if (!gatherComponents.TryGetValue(entity, out GatherComponent gather))
				{
					return;
				}

				if (!inventoryComponents.TryGetValue(entity, out InventoryComponent inventory))
				{
					return;
				}

				if (!transferResourcesComponents.TryGetValue(entity, out TransferResourcesComponent transferResources))
				{
					return;
				}
				
				if (!voronoiRequestComponents.TryGetValue(entity, out VoronoiRequestComponent request))
				{
					return;
				}

				if (job.CurrentAction == JobType.Refuge)
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				HandleStrike(fsm, inventory);

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				HandleDepositCompleted(fsm, job, transferResources);

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				HandleMovementDecision(entity, fsm, job, gather);

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				HandleNoJob(fsm, job, request);
			});
		}

		private void HandleNoJob(FSMComponent fsm, JobComponent job, VoronoiRequestComponent request)
		{
			if (fsm.currentBehaviour != Behaviours.Idle)
			{
				return;
			}

			if (job.CurrentAction == JobType.None && job.Profession != JobType.None)
			{
				job.CurrentAction = job.Profession;

				switch (job.Profession)
				{
					case JobType.ChopWood:
						request.Group = VoronoiGroup.Wood;
						break;

					case JobType.MineGold:
						request.Group = VoronoiGroup.Gold;
						break;

					case JobType.Fish:
						request.Group = VoronoiGroup.Food;
						break;
				}

				fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
			}
		}

		private void HandleStrike(FSMComponent fsm, InventoryComponent inventory)
		{
			if (fsm.currentBehaviour != Behaviours.Strike || inventory.Food <= 0)
			{
				return;
			}

			fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
		}

		private void HandleDepositCompleted(FSMComponent fsm, JobComponent job, TransferResourcesComponent transferResources)
		{
			if (fsm.currentBehaviour != Behaviours.Idle || job.CurrentAction != JobType.DepositResources || !transferResources.Completed)
			{
				return;
			}

			job.CurrentAction = job.Profession;
			fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
		}

		private void HandleMovementDecision(uint entity, FSMComponent fsm, JobComponent job, GatherComponent gather)
		{
			if (fsm.currentBehaviour != Behaviours.Idle)
			{
				return;
			}

			if (job.CurrentAction != JobType.DepositResources && !IsGatherJob(job.CurrentAction))
			{
				return;
			}

			uint targetId = job.CurrentAction == JobType.DepositResources ? job.TownCenter : gather.TargetResourceEntity;

			if (!positionComponents.TryGetValue(targetId, out PositionComponent<CoordinateType> objectivePosition))
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
				return;
			}

			if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> entityPosition))
			{
				return;
			}

			float distance = entityPosition.Position.DistanceTo(objectivePosition.Position);
			if (distance > 1f)
			{
				return;
			}

			fsm.transitionTransitionsFlag = job.CurrentAction == JobType.DepositResources
				? TransitionsFlags.ToTransferResources
				: TransitionsFlags.ToCollectResources;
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
			entityTypeComponents = null;
			fsmComponents = null;
			jobComponents = null;
			positionComponents = null;
			gatherComponents = null;
			inventoryComponents = null;
			transferResourcesComponents = null;
			voronoiRequestComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}