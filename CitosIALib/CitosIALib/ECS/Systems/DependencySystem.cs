using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public class DependencySystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityDependencyComponent> dependencies;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			dependencies =
				EcsManager.GetComponents<EntityDependencyComponent>();
		}

		public override void Execute(float deltaTime)
		{
			List<uint> destroyList = new List<uint>();

			foreach (KeyValuePair<uint, EntityDependencyComponent> pair in dependencies)
			{
				uint entity = pair.Key;

				EntityDependencyComponent dependency = pair.Value;

				if (!dependency.DestroyWithParent)
				{
					continue;
				}

				if (EcsManager.EntityExists(dependency.ParentEntityId))
				{
					continue;
				}

				destroyList.Add(entity);
			}

			for (int i = 0; i < destroyList.Count; i++)
			{
				EcsManager.DestroyEntity(destroyList[i]);
			}
		}

		public override void PostExecute(float deltaTime)
		{
			dependencies = null;
		}
	}
}