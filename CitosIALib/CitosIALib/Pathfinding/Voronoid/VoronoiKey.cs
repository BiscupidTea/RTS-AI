using System;
using CitosIALib.ECS.Components;

namespace CitosIALib.Pathfinding
{
	[Serializable]
	public struct VoronoiKey : IEquatable<VoronoiKey>
	{
		public TraversalType TraversalType;
		public VoronoiGroup Group;

		public bool Equals(VoronoiKey other)
		{
			return TraversalType == other.TraversalType &&
			       Group == other.Group;
		}

		public override int GetHashCode()
		{
			int hash = 17;

			hash = hash * 31 + TraversalType.GetHashCode();
			hash = hash * 31 + Group.GetHashCode();

			return hash;
		}
	}
}