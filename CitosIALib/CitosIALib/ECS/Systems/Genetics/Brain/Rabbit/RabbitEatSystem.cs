using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitEatSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, HungerComponent> hungerComponents;
		private ConcurrentDictionary<uint, AnimalBehaviourComponent> animalBehaviourComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			hungerComponents = EcsManager.GetComponents<HungerComponent>();
			animalBehaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();

			foreach (KeyValuePair<uint, HungerComponent> pair in hungerComponents)
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm) ||
				    fsm.currentBehaviour != Behaviours.Eat ||
				    fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				if (!fitnessComponents.ContainsKey(entity))
				{
					continue;
				}

				if (!animalBehaviourComponents.ContainsKey(entity))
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

				HungerComponent Hunger() => hungerComponents[Entity()];
				FitnessComponent Fitness() => fitnessComponents[Entity()];
				AnimalBehaviourComponent Behaviour() => animalBehaviourComponents[Entity()];
				FSMComponent Fsm() => fsmComponents[Entity()];

				Hunger().EatTimer += deltaTime;

				if (Hunger().EatTimer < Hunger().EatDuration)
				{
					return;
				}

				Hunger().EatTimer = 0f;
				Fitness().Value += 10.0f;

				Behaviour().Behaviour = AnimalBehaviourType.None;
				Fsm().transitionTransitionsFlag = TransitionsFlags.ToIdle;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			hungerComponents = null;
			animalBehaviourComponents = null;
			fitnessComponents = null;
			fsmComponents = null;

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			hungerComponents = null;
			animalBehaviourComponents = null;
			fitnessComponents = null;
			fsmComponents = null;

			entityExecute = null;
		}
	}
}