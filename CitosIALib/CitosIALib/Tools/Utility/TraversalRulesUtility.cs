using CitosIALib.Pathfinding;

namespace CitosIALib.Tools
{
	public static class TraversalRulesUtility
	{
		public static bool IsBlocked
		(
			TraversalType traversalType,
			NodeType nodeType
		)
		{
			switch (traversalType)
			{
				case TraversalType.Villager:
				{
					return VillagerTraversalRules.IsBlocked(nodeType);
				}

				case TraversalType.Builder:
				{
					return BuilderTraversalRules.IsBlocked(nodeType);
				}

				case TraversalType.Caravan:
				{
					return CaravanTraversalRules.IsBlocked(nodeType);
				}

				case TraversalType.Rabbit:
				{
					return RabbitTraversalRules.IsBlocked(nodeType);
				}
				
				case TraversalType.Lion:
				{
					return RabbitTraversalRules.IsBlocked(nodeType);
				}
			}

			return false;
		}

		public static int GetAdditionalCost
		(
			TraversalType traversalType,
			NodeType from,
			NodeType to
		)
		{
			switch (traversalType)
			{
				case TraversalType.Villager:
				{
					return VillagerTraversalRules.GetAdditionalCost(from, to);
				}

				case TraversalType.Builder:
				{
					return BuilderTraversalRules.GetAdditionalCost(from, to);
				}

				case TraversalType.Caravan:
				{
					return CaravanTraversalRules.GetAdditionalCost(from, to);
				}

				case TraversalType.Rabbit:
				{
					return RabbitTraversalRules.GetAdditionalCost(from, to);
				}
				
				case TraversalType.Lion:
				{
					return LionTraversalRules.GetAdditionalCost(from, to);
				}
			}

			return 0;
		}
	}
}