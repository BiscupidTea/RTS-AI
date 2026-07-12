using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public class BuilderDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;
		private ConcurrentDictionary<uint, VoronoiRequestComponent> voronoiRequestComponents;
		private ConcurrentDictionary<uint, JobComponent> jobComponents;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		private ConcurrentDictionary<uint, BuilderComponent> builderComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, ConstructionProgressComponent> constructionProgressComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			voronoiRequestComponents = EcsManager.GetComponents<VoronoiRequestComponent>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			builderComponents = EcsManager.GetComponents<BuilderComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			constructionProgressComponents = EcsManager.GetComponents<ConstructionProgressComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(EcsManager.GetEntitiesWithComponents(typeof(BuilderComponent)), pair =>
			{
				uint entity = pair;

				if (entityTypeComponents[entity].EntityType != EntityType.Builder)
				{
					return;
				}
				
				FSMComponent Fsm() => fsmComponents[entity];
				JobComponent Job() => jobComponents[entity];
				BuilderComponent Builder() => builderComponents[entity];
				InventoryComponent Inventory() => inventoryComponents[entity];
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

				HandleSearchConstruction(Fsm(), Builder());
				if (Fsm().transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				HandleCompletedConstruction(Fsm(), Job(), Builder());
				if (Fsm().transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				HandleStrike(Fsm(), Builder(), Inventory());
				if (Fsm().transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				HandleMoveToConstruction(entity, Fsm(), Builder());
			});
		}

		private void HandleNoJob(FSMComponent fsm, JobComponent job, VoronoiRequestComponent request)
		{
			if (fsm.currentBehaviour != Behaviours.Idle)
			{
				return;
			}

			if (job.CurrentAction == JobType.None)
			{
				job.CurrentAction = JobType.Build;
				job.Profession = JobType.Build;
				request.Group = VoronoiGroup.Construction;

				fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
			}
		}

		private void HandleSearchConstruction(FSMComponent fsm, BuilderComponent builder)
		{
			if (fsm.currentBehaviour != Behaviours.Idle)
			{
				return;
			}

			if (builder.TargetConstructionSite != 0)
			{
				return;
			}

			fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
		}

		private void HandleCompletedConstruction(FSMComponent fsm, JobComponent job, BuilderComponent builder)
		{
			if (builder.TargetConstructionSite == 0)
			{
				return;
			}

			if (positionComponents.ContainsKey(builder.TargetConstructionSite))
			{
				return;
			}

			builder.TargetConstructionSite = 0;
			builder.ReservedSlotNode = 0;
			builder.ProgressTimer = 0;

			job.CurrentAction = job.Profession;

			fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
		}

		private void HandleStrike(FSMComponent fsm, BuilderComponent builder, InventoryComponent inventory)
		{
			if (fsm.currentBehaviour != Behaviours.Strike)
			{
				return;
			}

			if (builder.TargetConstructionSite == 0)
			{
				return;
			}

			if (!constructionProgressComponents.TryGetValue(builder.TargetConstructionSite, out ConstructionProgressComponent progress))
			{
				return;
			}

			float nextPercent = progress.ProgressPercent + 1f;
			int targetWood = (int)(progress.RequiredWood * (nextPercent / 100f));
			int targetGold = (int)(progress.RequiredGold * (nextPercent / 100f));

			int woodNeeded = targetWood - progress.ConsumedWood;
			int goldNeeded = targetGold - progress.ConsumedGold;

			if (inventory.Food < 1)
			{
				return;
			}

			if (inventory.Wood < woodNeeded)
			{
				return;
			}

			if (inventory.Gold < goldNeeded)
			{
				return;
			}

			fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
		}

		private void HandleMoveToConstruction(uint entity, FSMComponent fsm, BuilderComponent builder)
		{
			if (fsm.currentBehaviour != Behaviours.Idle)
			{
				return;
			}

			if (builder.TargetConstructionSite == 0)
			{
				return;
			}

			if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> selfPosition))
			{
				return;
			}

			if (!positionComponents.TryGetValue(builder.TargetConstructionSite, out PositionComponent<CoordinateType> slotPosition))
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
				return;
			}

			float distance = selfPosition.Position.DistanceTo(slotPosition.Position);

			if (distance > 1f)
			{
				return;
			}

			fsm.transitionTransitionsFlag = TransitionsFlags.ToBuild;
		}

		public override void PostExecute(float deltaTime)
		{
			entityTypeComponents = null;
			jobComponents = null;
			voronoiRequestComponents = null;
			positionComponents = null;
			fsmComponents = null;
			builderComponents = null;
			inventoryComponents = null;
			constructionProgressComponents = null;
		}

		public override void Dispose() { }
	}
}