using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public class BuilderDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, BuilderComponent> builderComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			builderComponents = EcsManager.GetComponents<BuilderComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityTypeComponents, pair =>
			{
				uint entity = pair.Key;

				if (pair.Value.EntityType != EntityType.Builder)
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

				if (!builderComponents.TryGetValue(entity, out BuilderComponent builder))
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				HandleCompletedConstruction(fsm, job, builder);

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				HandleMoveToConstruction(entity, fsm, builder);
			});
		}

		private void HandleCompletedConstruction(FSMComponent fsm, JobComponent job, BuilderComponent builder)
		{
			if (builder.TargetConstructionSite == 0)
			{
				return;
			}

			if (builder.ProgressPercent < 100)
			{
				return;
			}

			builder.TargetConstructionSite = 0;
			builder.ProgressPercent = 0;
			builder.ProgressTimer = 0;

			job.CurrentAction = job.Profession;

			fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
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

			if (!positionComponents.TryGetValue(builder.TargetConstructionSite, out PositionComponent<CoordinateType> targetPos))
			{
				return;
			}

			if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> selfPos))
			{
				return;
			}

			float distance = selfPos.Position.DistanceTo(targetPos.Position);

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
			positionComponents = null;
			fsmComponents = null;
			builderComponents = null;
		}

		public override void Dispose()
		{
			
		}
	}
}