using System.Collections.Concurrent;
using System.Collections.Generic;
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
		private ConcurrentDictionary<uint, RabbitSenseComponent> rabbitSenseComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;
		private ConcurrentDictionary<uint, AnimalBehaviourComponent> behaviourComponents;
		private ConcurrentDictionary<uint, EscapeStateComponent<CoordinateType>> escapeStateComponents;

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			rabbitSenseComponents = EcsManager.GetComponents<RabbitSenseComponent>();

			brainComponents = EcsManager.GetComponents<BrainComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			behaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();

			foreach (KeyValuePair<uint, RabbitSenseComponent> pair in rabbitSenseComponents)
			{
				uint entity = pair.Key;

				if (escapeStateComponents[entity].PendingEvaluation)
				{
					continue;
				}

				if (fsmComponents[entity].currentBehaviour != Behaviours.Idle ||
				    fsmComponents[entity].transitionTransitionsFlag != TransitionsFlags.None)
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

				EntityThinkingComponent Thinking() => entityThinkingComponents[Entity()];
				BrainComponent Brain() => brainComponents[Thinking().Brains[(int)BrainType.FSM]];
				NeuralOutputComponent Output() => outputComponents[Brain().EntityOwnerID];
				FSMComponent Fsm() => fsmComponents[Entity()];
				AnimalBehaviourComponent Behaviour() => behaviourComponents[Entity()];

				if (Behaviour().Behaviour == AnimalBehaviourType.Eat)
				{
					Fsm().transitionTransitionsFlag = TransitionsFlags.ToEat;
					return;
				}

				if (Output().Values[0] < 0.5f)
				{
					Behaviour().Behaviour = AnimalBehaviourType.Eat;
					Fsm().transitionTransitionsFlag = TransitionsFlags.ToSearch;
				}
				else
				{
					Behaviour().Behaviour = AnimalBehaviourType.Escape;
					Fsm().transitionTransitionsFlag = TransitionsFlags.ToEscape;
				}
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			rabbitSenseComponents = null;
			brainComponents = null;
			outputComponents = null;
			fsmComponents = null;
			behaviourComponents = null;
			escapeStateComponents = null;

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			entityThinkingComponents = null;
			rabbitSenseComponents = null;
			brainComponents = null;
			outputComponents = null;
			fsmComponents = null;
			behaviourComponents = null;
			escapeStateComponents = null;

			entityExecute = null;
		}
	}
}