using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class BuildingSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, ConstructionProgressComponent> constructionProgressComponents;

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			constructionProgressComponents = EcsManager.GetComponents<ConstructionProgressComponent>();

			foreach (KeyValuePair<uint, ConstructionProgressComponent> pair in constructionProgressComponents)
			{
				if (!pair.Value.Completed)
				{
					continue;
				}

				if (pair.Value.ProgressPercent < 100f)
				{
					continue;
				}

				entityExecute.Add(pair.Key);
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityExecute, entity =>
			{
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

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			constructionProgressComponents = null;

			entityExecute = null;
		}
	}
}