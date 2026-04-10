using System;
using System.Collections.Generic;

namespace CitosIALib.Pathfinding
{
	public class BreadthPathfinder<NodeType, CoordType> : Pathfinder<NodeType, CoordType>
		where NodeType : INode<CoordType>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		protected override float Distance(NodeType A, NodeType B, IGraph<NodeType> graph)
		{
			return 0;
		}

		protected override ICollection<NodeType> GetNeighbors(NodeType node, IGraph<NodeType> graph)
		{
			return graph.GetNeighborsNodes(node.GetId());
		}

		protected override int MoveToNeighborCost(NodeType A, NodeType B, ITraversalRules<NodeType> rules)
		{
			return 1;
		}

		protected override bool NodesEquals(NodeType A, NodeType B)
		{
			return Equals(A, B);
		}
	}
}