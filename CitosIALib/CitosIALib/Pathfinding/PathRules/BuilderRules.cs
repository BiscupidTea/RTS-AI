namespace CitosIALib.Pathfinding
{
	public class BuilderRules<NodeType> : ITraversalRules<NodeType>
		where NodeType : INode
	{
		public bool IsBlocked(NodeType node)
		{
			return node.GetNodeType() == NodeTypeCost.Lagoon;
		}

		public int GetAdditionalCost(NodeType from, NodeType to)
		{
			if (to.GetNodeType() == NodeTypeCost.Mountain)
			{
				return (int)(to.GetNodeCost() * 0.3f);
			}

			return 0;
		}
	}
}