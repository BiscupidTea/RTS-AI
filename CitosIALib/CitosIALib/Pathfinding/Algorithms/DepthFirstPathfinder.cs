using System;
using System.Collections.Generic;

namespace CitosIALib.Pathfinding
{
	public class DepthFirstPathfinder<NodeType, CoordType> : Pathfinder<NodeType, CoordType>
		where NodeType : INode<CoordType>
		where CoordType : IEquatable<CoordType>,ICoordType<float, CoordType>, new()
	{
		protected override float Distance(NodeType A, NodeType B, IGraph<NodeType> graph)
		{
			return 0;
		}

		protected override ICollection<NodeType> GetNeighbors(NodeType node, IGraph<NodeType> graph)
		{
			List<NodeType> reverseNodes = new List<NodeType>();
			ICollection<NodeType> neighbors = graph.GetNeighborsNodes(node.GetId());

			List<NodeType> tempList = new List<NodeType>(neighbors);

			for (int i = tempList.Count - 1; i >= 0; i--)
			{
				reverseNodes.Add(tempList[i]);
			}

			return reverseNodes;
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