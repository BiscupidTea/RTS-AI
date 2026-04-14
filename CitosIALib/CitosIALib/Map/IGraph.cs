using System.Collections.Generic;
using CitosIALib.Tools;

public interface IGraph<NodeType> : ICollection<NodeType>, IService
{
    public ICollection<NodeType> GetNeighborsNodes(int nodeId);

    public float GetDistanceBetweenNodes(NodeType A, NodeType B);

    public ICollection<NodeType> GetAllNodes();

    public NodeType GetNode(int x, int y);
}