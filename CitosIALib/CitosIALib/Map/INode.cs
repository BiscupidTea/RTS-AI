using System;
using System.Collections.Generic;

public interface INode
{
    int GetId();
    void SetId(int id);

    bool GetBlocked();
    void SetBlocked(bool state);

    int GetNodeCost();
    void SetNodeCost(int cost);

    void SetNodeType(NodeType nodeType);
    NodeType GetNodeType();
}

public interface INode<Coordinate, NodeT> : INode 
    where Coordinate : IEquatable<Coordinate>
    where NodeT : INode<Coordinate, NodeT>
{
    void SetCoordinate(Coordinate coordinate);
    Coordinate GetCoordinate();

    void AddNeighbour(NodeT node);
    List<NodeT> GetNeighbours();

    void Init(Coordinate coordinate);
}