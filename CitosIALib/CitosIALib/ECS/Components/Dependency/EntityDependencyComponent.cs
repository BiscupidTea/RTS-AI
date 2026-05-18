namespace CitosIALib.ECS.Components
{
	public class EntityDependencyComponent : ECSComponent
	{
		public uint ParentEntityId;
		public bool DestroyWithParent;
	}
}