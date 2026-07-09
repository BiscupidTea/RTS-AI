using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public class DependencySystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityDependencyComponent> entityDependencyComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			entityDependencyComponents = EcsManager.GetComponents<EntityDependencyComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityDependencyComponents, pair =>
			{
				uint entity = pair.Key;

				EntityDependencyComponent dependency = pair.Value;

				if (!dependency.DestroyWithParent)
				{
					return;
				}

				if (EcsManager.EntityExists(dependency.ParentEntityId))
				{
					return;
				}

				EcsManager.AddComponent(entity, new DestroyComponent());
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityDependencyComponents = null;
		}
		
		public override void Dispose()
		{
		}
	}
}