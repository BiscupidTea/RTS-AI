using System;

namespace CitosIALib.ECS.Components
{
	public sealed class NodeCoordinateComponent<CoordType> : ECSComponent
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>
	{
		public CoordType Coordinate;
	}
}