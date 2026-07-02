using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypesComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;
		private ConcurrentDictionary<uint, AnimalBehaviourComponent> behaviourComponents;
		private ConcurrentDictionary<uint, EscapeStateComponent<CoordinateType>> escapeStateComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			entityTypesComponents = EcsManager.GetComponents<EntityTypeComponent>();

			brainComponents = EcsManager.GetComponents<BrainComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			behaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityThinkingComponents, pair =>
			{
				uint entity = pair.Key;
				EntityThinkingComponent entityThinkingComponent = pair.Value;

				if (brainComponents.TryGetValue(entityThinkingComponent.Brains[(int)BrainType.FSM], out BrainComponent fsmBrain))
				{
					if (fsmBrain.Type != BrainType.FSM)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (entityTypesComponents.TryGetValue(entity, out EntityTypeComponent entityType))
				{
					if (entityType.EntityType != EntityType.Rabbit)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (escapeStateComponents.TryGetValue(entity, out EscapeStateComponent<CoordinateType> state))
				{
					if (state.PendingEvaluation)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (!behaviourComponents.TryGetValue(entity, out AnimalBehaviourComponent behaviour))
				{
					return;
				}

				if (!outputComponents.TryGetValue(fsmBrain.EntityOwnerID, out NeuralOutputComponent output))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Idle)
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (behaviour.Behaviour == AnimalBehaviourType.Eat)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToEat;
					return;
				}

				float decision = output.Values[0];

				if (decision < 0.5f)
				{
					behaviour.Behaviour = AnimalBehaviourType.Eat;
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
				}
				else
				{
					behaviour.Behaviour = AnimalBehaviourType.Escape;
					fsm.transitionTransitionsFlag = TransitionsFlags.ToEscape;
				}
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;
			brainComponents = null;
			outputComponents = null;
			fsmComponents = null;
			behaviourComponents = null;
			escapeStateComponents = null;
		}

		public override void Dispose() { }
	}
}