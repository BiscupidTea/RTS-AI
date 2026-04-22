using System;
using System.Collections.Generic;

namespace CitosIALib.Pathfinding
{
	public class DepthFirstPathfinder<NodeT, CoordType> : Pathfinder<NodeT, CoordType>
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>,ICoordType<float, CoordType>, new()
	{
		protected override float Distance(NodeT A, NodeT B, IGraph<NodeT> graph)
		{
			return 0;
		}

		protected override ICollection<NodeT> GetNeighbors(NodeT node, IGraph<NodeT> graph)
		{
			List<NodeT> reverseNodes = new List<NodeT>();
			ICollection<NodeT> neighbors = graph.GetNeighborsNodes(node);

			List<NodeT> tempList = new List<NodeT>(neighbors);

			for (int i = tempList.Count - 1; i >= 0; i--)
			{
				reverseNodes.Add(tempList[i]);
			}

			return reverseNodes;
		}

		protected override int MoveToNeighborCost(NodeT A, NodeT B, ITraversalRules<NodeT> rules)
		{
			return 1;
		}

		protected override bool NodesEquals(NodeT A, NodeT B)
		{
			return Equals(A, B);
		}
	}
}