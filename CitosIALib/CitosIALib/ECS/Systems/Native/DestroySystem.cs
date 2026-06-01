using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public class DestroySystem : ECSSystem
	{
		private ConcurrentDictionary<uint, DestroyComponent> pendingToDestroy;
		
		public override void Initialize()
		{
			
		}

		public override void PreExecute(float deltaTime)
		{
			pendingToDestroy = EcsManager.GetComponents<DestroyComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, DestroyComponent> pair in pendingToDestroy)
			{
				EcsManager.DestroyEntity(pair.Key);
			}
		}

		public override void PostExecute(float deltaTime)
		{
			pendingToDestroy = null;
		}
		
		public override void Dispose()
		{
		}
	}
}