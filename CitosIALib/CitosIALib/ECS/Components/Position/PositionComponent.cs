namespace CitosIALib.ECS.Components
{
	public sealed class PositionComponent<CoordType> : ECSComponent
		where CoordType : ICoordType<float, CoordType>
	{
		public CoordType Position;
	}
}