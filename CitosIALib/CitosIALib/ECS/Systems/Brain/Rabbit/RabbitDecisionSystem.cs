using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, RabbitBrainComponent> rabbitBrainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;
		private ConcurrentDictionary<uint, AnimalBehaviourComponent> animalBehaviourComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			rabbitBrainComponents = EcsManager.GetComponents<RabbitBrainComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();
			animalBehaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(rabbitBrainComponents, pair =>
			{
				uint rabbitEntity = pair.Key;
				RabbitBrainComponent rabbitBrain = pair.Value;

				if (!fsmComponents.TryGetValue(rabbitEntity, out FSMComponent fsm))
				{
					return;
				}

				if (!outputComponents.TryGetValue(rabbitBrain.FSMBrain, out NeuralOutputComponent outputs))
				{
					return;
				}

				if (!animalBehaviourComponents.TryGetValue(rabbitEntity, out AnimalBehaviourComponent animalBehaviour))
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Idle)
				{
					return;
				}

				switch (animalBehaviour.Behaviour)
				{
					case AnimalBehaviourType.Eat:
						fsm.transitionTransitionsFlag = TransitionsFlags.ToEat;
						return;

					case AnimalBehaviourType.Escape:
						fsm.transitionTransitionsFlag = TransitionsFlags.ToEscape;
						return;
				}

				if (outputs.Values == null || outputs.Values.Length != 3)
				{
					return;
				}

				int bestIndex = 0;
				float bestValue = outputs.Values[0];

				for (int i = 1; i < outputs.Values.Length; i++)
				{
					if (outputs.Values[i] > bestValue)
					{
						bestValue = outputs.Values[i];
						bestIndex = i;
					}
				}

				switch (bestIndex)
				{
					case 0:
						animalBehaviour.Behaviour = AnimalBehaviourType.Eat;
						fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
						break;

					case 1:
						animalBehaviour.Behaviour = AnimalBehaviourType.Escape;
						fsm.transitionTransitionsFlag = TransitionsFlags.ToEscape;
						break;
				}
			});
		}

		public override void PostExecute(float deltaTime)
		{
			rabbitBrainComponents = null;
			outputComponents = null;
			animalBehaviourComponents = null;
			fsmComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}