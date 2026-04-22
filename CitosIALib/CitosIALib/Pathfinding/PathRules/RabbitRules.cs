namespace CitosIALib.Pathfinding
{
	public class RabbitRules<NodeT> : ITraversalRules<NodeT>
		where NodeT : INode
	{
		public bool IsBlocked(NodeT node)
		{
			return false;
		}

		public int GetAdditionalCost(NodeT from, NodeT to)
		{
			return 0;
		}
	}
}