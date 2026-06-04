namespace CitosIALib.ECS.Components
{
	public sealed class FlockingComponent<CoordType> : ECSComponent
		where CoordType : ICoordType<float, CoordType>
	{
		public CoordType Offset;

		public float NeighborRadius;
		public float MaxOffset;

		public float SeparationWeight;
		public float CohesionWeight;
		public float AlignmentWeight;
		public float DirectionWeight;
	}
}