namespace CitosIALib.Pathfinding
{
	public static class CaravanTraversalRules
	{
		public static bool IsBlocked(NodeType nodeType)
		{
			if (nodeType == NodeType.Lagoon) return true;
			if (nodeType == NodeType.Mountain) return true;
			
			return false;
		}

		public static int GetAdditionalCost(NodeType from, NodeType to)
		{
			if (to == NodeType.Sand)
			{
				return 15;
			}
			
			return 0;
		}
	}
}