using System.Collections.Generic;
using CitosIALib.Pathfinding;

namespace CitosIALib.ECS.Components
{
	public sealed class MovementComponent<CoordType> : ECSComponent
	where CoordType : ICoordType<float, CoordType>
	{
		public uint TargetId;
		
		public List<CoordType> Path;
		public int CurrentPathIndex;

		public float Speed;
		public TraversalType TraversalType;
	}
}