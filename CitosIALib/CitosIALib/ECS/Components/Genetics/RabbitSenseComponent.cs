namespace CitosIALib.ECS.Components
{
	public sealed class RabbitSenseComponent : ECSComponent
	{
		public float NearestLionDistanceNormalized;
		public float NearestDeadTreeDistanceNormalized;
		
		public float DirectionX;
		public float DirectionY;
	}
}