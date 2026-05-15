namespace CitosIALib.Pathfinding
{
	public static class VillagerTraversalRules
	{
		public static bool IsBlocked(NodeType node)
		{
			return node == NodeType.Lagoon;
		}

		public static int GetAdditionalCost(NodeType from, NodeType to)
		{
			return 0;
		}
	}
}