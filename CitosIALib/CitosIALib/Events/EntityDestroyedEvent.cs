using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.Events
{
	public struct EntityDestroyedEvent : IEvent
	{
		public uint EntityId;
		public EntityType EntityType;
		public CoordinateType Position;

		public void Assign(params object[] parameters)
		{
			EntityId = (uint)parameters[0];
			EntityType = (EntityType)parameters[1];
			Position = (CoordinateType)parameters[2];
		}

		public void Reset()
		{
			EntityId = 0;
			EntityType = EntityType.None;
			Position = default;
		}
	}
}