using CitosIALib.ECS;
using CitosIALib.Tools;

namespace CitosIALib.Events
{
	public struct ComponentAddedEvent<ComponentType> : IEvent where ComponentType : ECSComponent
	{
		public uint EntityId;
		public ComponentType Component;

		public void Assign(params object[] parameters)
		{
			EntityId = (uint)parameters[0];
			Component = (ComponentType)parameters[1];
		}

		public void Reset()
		{
			EntityId = 0;
			Component = null;
		}
	}
}