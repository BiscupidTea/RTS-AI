using System;
using System.Collections.Generic;

namespace CitosIALib.Pathfinding
{
	public class DijkstraPathfinder<NodeT, CoordType> : Pathfinder<NodeT, CoordType>
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		protected override float Distance(NodeT A, NodeT B, IGraph<NodeT> graph)
		{
			return 0;
		}

		protected override ICollection<NodeT> GetNeighbors(NodeT node, IGraph<NodeT> graph)
		{
			return graph.GetNeighborsNodes(node);
		}

		protected override int MoveToNeighborCost(NodeT A, NodeT B, ITraversalRules<NodeT> rules)
		{
			return B.GetNodeCost() + rules.GetAdditionalCost(A, B);
		}

		protected override bool NodesEquals(NodeT A, NodeT B)
		{
			return Equals(A, B);
		}
	}
}