using System.Collections.Concurrent;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.ECS
{
	public abstract class ECSSystem
	{
		protected ECSManager EcsManager => ServiceProvider.Instance.GetService<ECSManager>();
		protected ConcurrentDictionary<uint, FSMComponent> fsmComponents;
		
		public abstract void Initialize();
		public abstract void PreExecute(float deltaTime);
		public abstract void Execute(float deltaTime);
		public abstract void PostExecute(float deltaTime);
		public abstract void Dispose();
	}
}