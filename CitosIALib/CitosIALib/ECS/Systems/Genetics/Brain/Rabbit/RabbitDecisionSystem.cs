using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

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

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			entityTypesComponents = EcsManager.GetComponents<EntityTypeComponent>();

			brainComponents = EcsManager.GetComponents<BrainComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			behaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();

			foreach (KeyValuePair<uint, EntityThinkingComponent> pair in entityThinkingComponents)
			{
				uint entity = pair.Key;

				if (!entityTypesComponents.TryGetValue(entity, out EntityTypeComponent entityType) ||
				    entityType.EntityType != EntityType.Rabbit)
				{
					continue;
				}

				if (!brainComponents.TryGetValue(pair.Value.Brains[(int)BrainType.FSM], out BrainComponent brain) ||
				    brain.Type != BrainType.FSM)
				{
					continue;
				}

				if (!escapeStateComponents.TryGetValue(entity, out EscapeStateComponent<CoordinateType> state) ||
				    state.PendingEvaluation)
				{
					continue;
				}

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm) ||
				    fsm.currentBehaviour != Behaviours.Idle ||
				    fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				if (!behaviourComponents.ContainsKey(entity))
				{
					continue;
				}

				if (!outputComponents.ContainsKey(brain.EntityOwnerID))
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
			entityTypesComponents = null;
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
			entityTypesComponents = null;
			brainComponents = null;
			outputComponents = null;
			fsmComponents = null;
			behaviourComponents = null;
			escapeStateComponents = null;

			entityExecute = null;
		}
	}
}