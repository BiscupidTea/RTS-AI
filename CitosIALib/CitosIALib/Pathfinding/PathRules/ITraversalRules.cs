namespace CitosIALib.Pathfinding
{
	public interface ITraversalRules<NodeType>
	{
		bool IsBlocked(NodeType node);
		int GetAdditionalCost(NodeType from, NodeType to);
	}
}