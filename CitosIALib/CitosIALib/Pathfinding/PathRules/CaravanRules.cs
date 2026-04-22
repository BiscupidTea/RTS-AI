namespace CitosIALib.Pathfinding
{
	public class CaravanRules<NodeT> : ITraversalRules<NodeT>
		where NodeT : INode
	{
		public bool IsBlocked(NodeT node)
		{
			NodeType type = node.GetNodeType();

			if (type == NodeType.Lagoon) return true;
			if (type == NodeType.Mountain) return true;

			return false;
		}

		public int GetAdditionalCost(NodeT from, NodeT to)
		{
			if (to.GetNodeType() == NodeType.Sand)
			{
				return (int)(to.GetNodeCost() * 0.15f);
			}

			return 0;
		}
	}
}