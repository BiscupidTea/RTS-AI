using CitosIALib.Tools;

namespace CitosIALib.Events
{
	public struct EntityDestroyedEvent : IEvent
	{
		public uint EntityId;

		public void Assign(params object[] parameters)
		{
			EntityId = (uint)parameters[0];
		}

		public void Reset()
		{
			EntityId = 0;
		}
	}
}