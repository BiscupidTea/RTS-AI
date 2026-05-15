namespace CitosIALib.Pathfinding
{
	public static class RabbitTraversalRules
	{
		public static bool IsBlocked(NodeType nodeType)
		{
			return nodeType == NodeType.Lagoon;
		}

		public static int GetAdditionalCost(NodeType from, NodeType to)
		{
			return 0;
		}
	}
}