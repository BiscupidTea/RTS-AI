using System;

namespace CitosIALib.Pathfinding
{
	public struct VoronoiKey : IEquatable<VoronoiKey>
	{
		public TraversalType TraversalType;

		public EntityType EntityType;
		public NodeType NodeType;

		public bool SearchEntity;

		public bool Equals(VoronoiKey other)
		{
			return TraversalType == other.TraversalType && EntityType == other.EntityType && NodeType == other.NodeType &&
			       SearchEntity == other.SearchEntity;
		}

		public override bool Equals(object obj)
		{
			return obj is VoronoiKey other && Equals(other);
		}

		public override int GetHashCode()
		{
			return HashCode.Combine((int)TraversalType, (int)EntityType, (int)NodeType, SearchEntity);
		}
	}
}