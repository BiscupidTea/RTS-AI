using System.Collections.Generic;
using CitosIALib.Tools;

public interface IGraph<NodeT> : ICollection<NodeT>, IService
{
	public ICollection<NodeT> GetNeighborsNodes(NodeT node);
	public float GetDistanceBetweenNodes(NodeT A, NodeT B);
	public ICollection<NodeT> GetAllNodes();
	
	public NodeT SearchNearNode(float x, float y);
	
	public bool TryGetNode(int x, int y, out NodeT node);
	public bool TryGetNode(uint id, out NodeT node);
}