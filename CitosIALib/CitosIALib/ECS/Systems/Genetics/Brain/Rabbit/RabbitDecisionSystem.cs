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
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, RabbitSenseComponent> rabbitSenseComponents;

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
			behaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();

			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			rabbitSenseComponents = EcsManager.GetComponents<RabbitSenseComponent>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			// foreach (KeyValuePair<uint, EntityThinkingComponent> pair in entityThinkingComponents)
			// {
			// 	uint entity = pair.Key;
			//
			// 	if (entityTypesComponents[entity].EntityType != EntityType.Rabbit)
			// 	{
			// 		continue;
			// 	}
			//
			// 	FSMComponent fsm = fsmComponents[entity];
			//
			// 	if (fsm.currentBehaviour != Behaviours.Idle ||
			// 	    fsm.transitionTransitionsFlag != TransitionsFlags.None)
			// 	{
			// 		continue;
			// 	}
			//
			// 	entityExecute.Add(entity);
			// }
		}

		public override void Execute(float deltaTime)
		{
			// Parallel.ForEach(entityExecute, entity =>
			// {
			// 	EscapeStateComponent<CoordinateType> state = escapeStateComponents[entity];
			// 	EntityThinkingComponent thinking = entityThinkingComponents[entity];
			// 	BrainComponent brain = brainComponents[thinking.Brains[(int)BrainType.FSM]];
			// 	NeuralOutputComponent output = outputComponents[brain.EntityOwnerId];
			// 	PositionComponent<CoordinateType> position = positionComponents[entity];
			// 	 RabbitSenseComponent sense = rabbitSenseComponents[entity];
			// 	 FitnessComponent fitness = fitnessComponents[entity];
			//
			// 	FSMComponent fsm = fsmComponents[entity];
			// 	AnimalBehaviourComponent behaviour = behaviourComponents[entity];
			//
			// 	 if (escapeStateComponents[entity].PendingEvaluation)
			// 	 {
			// 	 	float reward = state.PreviousLionDistance - sense.NearestLionDistanceNormalized;
			// 	
			// 	 	if (state.PreviousPosition.DistanceTo(position.Position) < 0.01f)
			// 	 	{
			// 	 		reward -= 0.05f;
			// 	 	}
			// 	
			// 	 	fitness.Value += reward;
			// 	
			// 	 	state.PendingEvaluation = false;
			// 	 	return;
			// 	 }
			//
			// 	if (behaviour.Behaviour == AnimalBehaviourType.Eat)
			// 	{
			// 		fsm.transitionTransitionsFlag = TransitionsFlags.ToEat;
			// 		return;
			// 	}
			//
			// 	if (output.Values[0] < 0.5f)
			// 	{
			// 		behaviour.Behaviour = AnimalBehaviourType.Eat;
			// 		fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
			// 	}
			// 	else
			// 	{
			// 		behaviour.Behaviour = AnimalBehaviourType.Escape;
			// 		fsm.transitionTransitionsFlag = TransitionsFlags.ToEscape;
			// 	}
			// });
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;

			brainComponents = null;
			outputComponents = null;
			behaviourComponents = null;

			escapeStateComponents = null;
			positionComponents = null;
			fitnessComponents = null;
			rabbitSenseComponents = null;

			fsmComponents = null;

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;

			brainComponents = null;
			outputComponents = null;
			behaviourComponents = null;

			escapeStateComponents = null;
			positionComponents = null;
			fitnessComponents = null;
			rabbitSenseComponents = null;

			fsmComponents = null;

			entityExecute = null;
		}
	}
}