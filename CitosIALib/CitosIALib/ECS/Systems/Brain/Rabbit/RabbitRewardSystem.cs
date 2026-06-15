using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitRewardSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, HungerComponent> hungerComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			hungerComponents = EcsManager.GetComponents<HungerComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(hungerComponents, pair =>
			{
				uint entity = pair.Key;
				HungerComponent hunger = pair.Value;

				if (!fitnessComponents.TryGetValue(entity, out FitnessComponent fitness))
				{
					return;
				}

				fitness.Value = hunger.TotalFoodConsumed;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			hungerComponents = null;
			fitnessComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}