namespace CitosIALib.ECS.Components
{
	public class PositionComponent<CoordType> : ECSComponent
		where CoordType : ICoordType<float, CoordType>
	{
		public CoordType Position;
	}
}