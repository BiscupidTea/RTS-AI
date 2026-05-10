using System.Collections.Generic;
using CitosIALib.Pathfinding;

namespace CitosIALib.ECS.Components
{
	public class MovementComponent<CoordType> : ECSComponent
	where CoordType : ICoordType<float, CoordType>
	{
		public CoordType TargetPosition;
		
		public List<CoordType> Path;
		public int CurrentPathIndex;

		public float Speed;
		public TraversalType TraversalType;
	}
}