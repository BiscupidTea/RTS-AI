using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class LionRewardSystem : ECSSystem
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
			Parallel.ForEach(fitnessComponents, pair =>
			{
				uint entity = pair.Key;

				if (!hungerComponents.TryGetValue(entity, out HungerComponent hunger))
				{
					return;
				}

				FitnessComponent fitness = pair.Value;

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