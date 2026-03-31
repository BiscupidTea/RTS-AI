namespace CitosIALib.ECS
{
	public class ECSEntity
	{
		private class EntityID
		{
			private static uint lastEntityID = 0;
			internal static uint GetNew() => lastEntityID++;
		}

		private uint id;

		public ECSEntity()
		{
			id = EntityID.GetNew();
		}

		public uint GetID() => id;
	}
}