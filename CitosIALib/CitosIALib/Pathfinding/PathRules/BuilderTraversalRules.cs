namespace CitosIALib.Pathfinding
{
	public static class BuilderTraversalRules
	{
		public static bool IsBlocked(NodeType nodeType)
		{
			return nodeType == NodeType.Lagoon;
		}

		public static int GetAdditionalCost(NodeType from, NodeType to)
		{
			switch (to)
			{
				case NodeType.Mountain:
				{
					return 10;
				}
			}

			return 0;
		}
	}
}