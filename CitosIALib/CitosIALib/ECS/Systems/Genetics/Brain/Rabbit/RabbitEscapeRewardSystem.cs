using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitEscapeRewardSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;
		private ConcurrentDictionary<uint, RabbitSenseComponent> rabbitSenseComponents;

		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, EscapeStateComponent<CoordinateType>> escapeStateComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			rabbitSenseComponents = EcsManager.GetComponents<RabbitSenseComponent>();

			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();

			foreach (KeyValuePair<uint, RabbitSenseComponent> pair in rabbitSenseComponents)
			{
				uint entity = pair.Key;
				
				if (!escapeStateComponents[entity].PendingEvaluation)
				{
					continue;
				}

				entityExecute.Add(entity);
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityExecute, pair =>
			{
				uint Entity() => pair;

				FitnessComponent Fitness() => fitnessComponents[Entity()];
				EscapeStateComponent<CoordinateType> EscapeState() => escapeStateComponents[Entity()];
				PositionComponent<CoordinateType> Position() => positionComponents[Entity()];
				RabbitSenseComponent Sense() => rabbitSenseComponents[Entity()];

				float currentThreat = Sense().NearestLionDistanceNormalized;

				float reward = 0f;

				float threatImprovement = EscapeState().PreviousThreat - currentThreat;

				if (threatImprovement > 0f)
				{
					reward += threatImprovement;
				}

				float dx = EscapeState().PreviousPosition.X - Position().Position.X;
				float dy = EscapeState().PreviousPosition.Y - Position().Position.Y;

				float distanceSquared = dx * dx + dy * dy;

				if (distanceSquared < 0.1f)
				{
					Fitness().Value -= 0.05f;
				}

				Fitness().Value += reward;

				if (Fitness().Value < 0f)
				{
					Fitness().Value = 0f;
				}

				EscapeState().PendingEvaluation = false;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			rabbitSenseComponents = null;
			fitnessComponents = null;
			escapeStateComponents = null;
			positionComponents = null;

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			entityThinkingComponents = null;
			rabbitSenseComponents = null;
			fitnessComponents = null;
			escapeStateComponents = null;
			positionComponents = null;

			entityExecute = null;
		}
	}
}