using System.Collections.Generic;
using CitosIALib.Tools;

public interface IGraph<NodeT> : ICollection<NodeT>, IService
{
    public ICollection<NodeT> GetNeighborsNodes(NodeT node);

    public float GetDistanceBetweenNodes(NodeT A, NodeT B);

    public ICollection<NodeT> GetAllNodes();

    public NodeT GetNode(int x, int y);
}