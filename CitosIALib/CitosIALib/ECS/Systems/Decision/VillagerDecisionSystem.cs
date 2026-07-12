using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public class VillagerDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, VoronoiRequestComponent> voronoiRequestComponents;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		private ConcurrentDictionary<uint, GatherComponent> gatherComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, TransferResourcesComponent> transferResourcesComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			jobComponents = EcsManager.GetComponents<JobComponent>();
			voronoiRequestComponents = EcsManager.GetComponents<VoronoiRequestComponent>();

			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			gatherComponents = EcsManager.GetComponents<GatherComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			transferResourcesComponents = EcsManager.GetComponents<TransferResourcesComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(gatherComponents, pair =>
			{
				uint entity = pair.Key;

				FSMComponent Fsm() => fsmComponents[entity];
				JobComponent Job() => jobComponents[entity];
				GatherComponent Gather() => gatherComponents[entity];
				InventoryComponent Inventory() => inventoryComponents[entity];
				TransferResourcesComponent Transfer() => transferResourcesComponents[entity];
				VoronoiRequestComponent Request() => voronoiRequestComponents[entity];


				if (Fsm().transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (Job().CurrentAction == JobType.Refuge)
				{
					return;
				}


				HandleNoJob(Fsm(), Job(), Request());
				if (Fsm().transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}


				HandleDepositCompleted(Fsm(), Job(), Transfer());
				if (Fsm().transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}


				HandleStrike(Fsm(), Inventory());
				if (Fsm().transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}


				HandleMove(Fsm(), Job(), Gather(), entity);
			});
		}


		private void HandleNoJob(FSMComponent fsm, JobComponent job, VoronoiRequestComponent request)
		{
			if (fsm.currentBehaviour != Behaviours.Idle)
			{
				return;
			}

			if (job.CurrentAction != JobType.None)
			{
				return;
			}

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

				default:
					return;
			}

			fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
		}


		private void HandleDepositCompleted(FSMComponent fsm, JobComponent job, TransferResourcesComponent transfer)
		{
			if (fsm.currentBehaviour != Behaviours.Idle)
			{
				return;
			}

			if (job.CurrentAction != JobType.DepositResources)
			{
				return;
			}

			if (!transfer.Completed)
			{
				return;
			}

			job.CurrentAction = job.Profession;
			fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
		}


		private void HandleStrike(FSMComponent fsm, InventoryComponent inventory)
		{
			if (fsm.currentBehaviour != Behaviours.Strike)
			{
				return;
			}

			if (inventory.Food <= 0)
			{
				return;
			}

			fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
		}


		private void HandleMove(FSMComponent fsm, JobComponent job, GatherComponent gather, uint entity)
		{
			if (fsm.currentBehaviour != Behaviours.Idle)
			{
				return;
			}

			if (!IsGatherJob(job.CurrentAction) && job.CurrentAction != JobType.DepositResources)
			{
				return;
			}

			uint target = job.CurrentAction == JobType.DepositResources ? job.TownCenter : gather.TargetResourceEntity;


			if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> self))
			{
				return;
			}

			if (!positionComponents.TryGetValue(target, out PositionComponent<CoordinateType> objective))
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
				return;
			}

			float distance = self.Position.DistanceTo(objective.Position);

			if (distance > 1f)
			{
				return;
			}

			if (job.CurrentAction == JobType.DepositResources)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToTransferResources;
			}
			else
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToCollectResources;
			}
		}


		private bool IsGatherJob(JobType job)
		{
			switch (job)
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
			jobComponents = null;
			voronoiRequestComponents = null;
			positionComponents = null;
			fsmComponents = null;
			gatherComponents = null;
			inventoryComponents = null;
			transferResourcesComponents = null;
		}


		public override void Dispose()
		{
			jobComponents = null;
			voronoiRequestComponents = null;
			positionComponents = null;
			fsmComponents = null;
			gatherComponents = null;
			inventoryComponents = null;
			transferResourcesComponents = null;
		}
	}
}