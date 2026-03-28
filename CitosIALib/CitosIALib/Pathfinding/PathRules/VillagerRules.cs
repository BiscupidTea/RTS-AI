namespace CitosIALib.Pathfinding
{
	public class VillagerRules<NodeType> : ITraversalRules<NodeType>
		where NodeType : INode
	{
		public bool IsBlocked(NodeType node)
		{
			return node.GetNodeType() == NodeTypeCost.Lagoon;
		}

		public int GetAdditionalCost(NodeType from, NodeType to)
		{
			return 0;
		}
	}
}