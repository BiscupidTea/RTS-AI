namespace CitosIALib.ECS
{
	public abstract class ECSSystem
	{
		protected ECSManager manager;

		internal void SetManager(ECSManager ecsManager)
		{
			manager = ecsManager;
		}

		public virtual void Initialize() { }
		public virtual void PreExecute(float deltaTime) { }
		public virtual void Execute(float deltaTime) { }
		public virtual void PostExecute(float deltaTime) { }
	}
}