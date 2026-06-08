namespace CitosIALib.ECS.Components
{
	public sealed class AlarmComponent : ECSComponent
	{
		public bool Active;

		public float ShelteredTime;
		public float CurrentShelteredTimer;

		public int TotalUnits;
		public int ShelteredUnits;

		public bool UnitsCollected;
	}
}