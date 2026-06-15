using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitEatSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, HungerComponent> hungerComponents;
		private ConcurrentDictionary<uint, AnimalBehaviourComponent> animalBehaviourComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			hungerComponents = EcsManager.GetComponents<HungerComponent>();
			animalBehaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(hungerComponents, pair =>
			{
				uint entity = pair.Key;
				HungerComponent hunger = pair.Value;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Eat || fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				hunger.EatTimer += deltaTime;

				if (hunger.EatTimer < hunger.EatDuration)
				{
					return;
				}

				hunger.EatTimer = 0f;
				hunger.TotalFoodConsumed++;

				if (animalBehaviourComponents.TryGetValue(entity, out AnimalBehaviourComponent behaviour))
				{
					behaviour.Behaviour = AnimalBehaviourType.None;
				}

				fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			hungerComponents = null;
			animalBehaviourComponents = null;
			fsmComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}