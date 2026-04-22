namespace CitosIALib.Pathfinding
{
	public class BuilderRules<NodeT> : ITraversalRules<NodeT>
		where NodeT : INode
	{
		public bool IsBlocked(NodeT node)
		{
			return node.GetNodeType() == NodeType.Lagoon;
		}

		public int GetAdditionalCost(NodeT from, NodeT to)
		{
			if (to.GetNodeType() == NodeType.Mountain)
			{
				return (int)(to.GetNodeCost() * 0.3f);
			}

			return 0;
		}
	}
}