namespace CitosIALib.Pathfinding
{
	public class VillagerRules<NodeT> : ITraversalRules<NodeT>
		where NodeT : INode
	{
		public bool IsBlocked(NodeT node)
		{
			return node.GetNodeType() == NodeType.Lagoon;
		}

		public int GetAdditionalCost(NodeT from, NodeT to)
		{
			return 0;
		}
	}
}