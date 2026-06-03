using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class BuildingSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, ConstructionProgressComponent> constructionProgressComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			constructionProgressComponents = EcsManager.GetComponents<ConstructionProgressComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(constructionProgressComponents, pair =>
			{
				uint entity = pair.Key;
				ConstructionProgressComponent progress = pair.Value;

				if (!progress.Completed)
				{
					return;
				}

				if (progress.ProgressPercent < 100f)
				{
					return;
				}

				if (EcsManager.HasComponent<DestroyComponent>(entity))
				{
					return;
				}

				EcsManager.AddComponent(entity, new DestroyComponent());
			});
		}

		public override void PostExecute(float deltaTime)
		{
			constructionProgressComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}