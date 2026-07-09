using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class LionDecisionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypesComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;

		private ConcurrentDictionary<uint, AnimalBehaviourComponent> behaviourComponents;
		private ConcurrentDictionary<uint, LionSenseComponent> lionSenseComponents;

		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;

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
			lionSenseComponents = EcsManager.GetComponents<LionSenseComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			// foreach (KeyValuePair<uint, EntityThinkingComponent> pair in entityThinkingComponents)
			// {
			// 	if (entityTypesComponents[pair.Key].EntityType != EntityType.Lion)
			// 	{
			// 		continue;
			// 	}
			//
			// 	if (fsmComponents[pair.Key].currentBehaviour != Behaviours.Idle ||
			// 	    fsmComponents[pair.Key].transitionTransitionsFlag != TransitionsFlags.None)
			// 	{
			// 		continue;
			// 	}
			// 	
			// 	entityExecute.Add(pair.Key);
			// }
		}

		public override void Execute(float deltaTime)
		{
			// Parallel.ForEach(entityExecute, pair =>
			// {
			// 	uint entity() => pair;
			//
			// 	AnimalBehaviourComponent CurrentBehaviour() => behaviourComponents[entity()];
			// 	FSMComponent CurrentFsm() => fsmComponents[entity()];
			// 	MovementComponent<CoordinateType> MovementComponent() => movementComponents[entity()];
			// 	LionSenseComponent LionSenseComponent() => lionSenseComponents[entity()];
			// 	BrainComponent BrainComponent() => brainComponents[entityThinkingComponents[entity()].Brains[(int)BrainType.FSM]];
			// 	NeuralOutputComponent NeuralOutput() => outputComponents[BrainComponent().EntityOwnerId];
			//
			// 	if (NeuralOutput().Values[0] < 0.5f)
			// 	{
			// 		if (LionSenseComponent().NearestRabbitEntity == 0)
			// 		{
			// 			return;
			// 		}
			//
			// 		CurrentBehaviour().Behaviour = AnimalBehaviourType.HuntRabbit;
			// 		MovementComponent().TargetId = LionSenseComponent().NearestRabbitEntity;
			// 	}
			// 	else
			// 	{
			// 		if (LionSenseComponent().NearestCaravanEntity == 0)
			// 		{
			// 			return;
			// 		}
			//
			// 		CurrentBehaviour().Behaviour = AnimalBehaviourType.HuntCaravan;
			// 		MovementComponent().TargetId = LionSenseComponent().NearestCaravanEntity;
			// 	}
			//
			// 	CurrentFsm().transitionTransitionsFlag = TransitionsFlags.ToPathing;
			// });
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;
			brainComponents = null;
			outputComponents = null;
			behaviourComponents = null;
			lionSenseComponents = null;
			movementComponents = null;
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
			lionSenseComponents = null;
			movementComponents = null;
			fsmComponents = null;
			entityExecute = null;
		}
	}
}