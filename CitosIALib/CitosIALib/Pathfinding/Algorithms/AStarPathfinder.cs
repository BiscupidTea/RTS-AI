using System;
using System.Collections.Generic;

namespace CitosIALib.Pathfinding
{
	public class AStarPathfinder<NodeType, CoordType> : Pathfinder<NodeType, CoordType>
		where NodeType : INode<CoordType>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		protected override float Distance(NodeType A, NodeType B, IGraph<NodeType> graph)
		{
			CoordType coordA = A.GetCoordinate();
			CoordType coordB = B.GetCoordinate();

			float dx = Math.Abs(coordA.X - coordB.X);
			float dy = Math.Abs(coordA.Y - coordB.Y);

			return dx + dy;
		}

		protected override ICollection<NodeType> GetNeighbors(NodeType node, IGraph<NodeType> graph)
		{
			return graph.GetNeighborsNodes(node.GetId());
		}

		protected override int MoveToNeighborCost(NodeType A, NodeType B, ITraversalRules<NodeType> rules)
		{
			return B.GetNodeCost() + rules.GetAdditionalCost(A, B);
		}

		protected override bool NodesEquals(NodeType A, NodeType B)
		{
			return Equals(A, B);
		}
	}
}