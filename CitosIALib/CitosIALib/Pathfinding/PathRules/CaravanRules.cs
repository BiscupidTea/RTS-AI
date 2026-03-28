namespace CitosIALib.Pathfinding
{
	public class CaravanRules<NodeType> : ITraversalRules<NodeType>
		where NodeType : INode
	{
		public bool IsBlocked(NodeType node)
		{
			NodeTypeCost type = node.GetNodeType();

			if (type == NodeTypeCost.Lagoon) return true;
			if (type == NodeTypeCost.Mountain) return true;

			return false;
		}

		public int GetAdditionalCost(NodeType from, NodeType to)
		{
			if (to.GetNodeType() == NodeTypeCost.Sand)
			{
				return (int)(to.GetNodeCost() * 0.15f);
			}

			return 0;
		}
	}
}