namespace CitosIALib.Pathfinding
{
	public class RabbitRules<NodeType> : ITraversalRules<NodeType>
		where NodeType : INode
	{
		public bool IsBlocked(NodeType node)
		{
			return false;
		}

		public int GetAdditionalCost(NodeType from, NodeType to)
		{
			return 0;
		}
	}
}