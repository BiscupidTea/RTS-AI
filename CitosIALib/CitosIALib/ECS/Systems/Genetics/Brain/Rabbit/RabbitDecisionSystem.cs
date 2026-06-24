using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;
		private ConcurrentDictionary<uint, AnimalBehaviourComponent> behaviourComponents;
		private ConcurrentDictionary<uint, EscapeStateComponent<CoordinateType>> escapeStateComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			behaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(brainComponents, pair =>
			{
				uint brainEntity = pair.Key;
				BrainComponent brain = pair.Value;

				if (brain.Type != BrainType.FSM)
				{
					return;
				}

				if (brain.Species != EntityType.Rabbit)
				{
					return;
				}

				uint owner = brain.OwnerEntity;

				if (!fsmComponents.TryGetValue(owner, out FSMComponent fsm))
				{
					return;
				}

				if (!outputComponents.TryGetValue(brainEntity, out NeuralOutputComponent output))
				{
					return;
				}

				if (!behaviourComponents.TryGetValue(owner, out AnimalBehaviourComponent behaviour))
				{
					return;
				}

				if (escapeStateComponents.TryGetValue(owner, out EscapeStateComponent<CoordinateType> state))
				{
					if (state.PendingEvaluation)
					{
						return;
					}
				}

				if (fsm.currentBehaviour != Behaviours.Idle)
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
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
			brainComponents = null;
			outputComponents = null;
			fsmComponents = null;
			behaviourComponents = null;
			escapeStateComponents = null;
		}

		public override void Dispose() { }
	}
}