using System;
using System.Collections;
using System.Collections.Generic;
using CitosIALib.Tools;

public class Grapf<NodeType, CoordType> : IGraph<NodeType>
	where NodeType : INode<CoordType>, new()
	where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
{
	public bool IsPersistance => false;
	private int id = 0;

	private NodeType[,] grid;
	private Dictionary<int, NodeType> nodes = new Dictionary<int, NodeType>();

	private int width;
	private int height;
	private float nodeGap;

	public Grapf(int rows, int columns, float nodeGap)
	{
		width = rows;
		height = columns;
		this.nodeGap = nodeGap;

		grid = new NodeType[width, height];

		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				NodeType node = new NodeType();
				CoordType coord = new CoordType();

				coord.Init(x * nodeGap, y * nodeGap);

				node.SetCoordinate(coord);
				node.SetBloqued(false);
				node.SetNodeCost(0);
				node.SetId(id);

				grid[x, y] = node;
				nodes.Add(id, node);

				id++;
			}
		}

		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				SetNeighbors(x, y);
			}
		}
	}

	private void SetNeighbors(int x, int y)
	{
		NodeType node = grid[x, y];

		if (x > 0)
		{
			node.AddNeighbour(grid[x - 1, y].GetId());
		}

		if (x < width - 1)
		{
			node.AddNeighbour(grid[x + 1, y].GetId());
		}

		if (y > 0)
		{
			node.AddNeighbour(grid[x, y - 1].GetId());
		}

		if (y < height - 1)
		{
			node.AddNeighbour(grid[x, y + 1].GetId());
		}
	}

	public ICollection<NodeType> GetNeighborsNodes(int nodeId)
	{
		List<NodeType> neighbors = new List<NodeType>();

		List<int> ids = nodes[nodeId].GetNeighboursID();

		for (int i = 0; i < ids.Count; i++)
		{
			neighbors.Add(nodes[ids[i]]);
		}

		return neighbors;
	}

	public float GetDistanceBetweenNodes(NodeType A, NodeType B)
	{
		return A.GetCoordinate().DistanceTo(B.GetCoordinate());
	}

	public NodeType SerchNearNode(float x, float y)
	{
		int gridX = (int)(x / nodeGap);
		int gridY = (int)(y / nodeGap);

		if (gridX < 0) gridX = 0;
		if (gridY < 0) gridY = 0;
		if (gridX >= width) gridX = width - 1;
		if (gridY >= height) gridY = height - 1;

		return grid[gridX, gridY];
	}

	public IEnumerator<NodeType> GetEnumerator()
	{
		return nodes.Values.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	public void Add(NodeType item)
	{
		nodes.Add(item.GetId(), item);
	}

	public void Clear()
	{
		nodes.Clear();
	}

	public bool Contains(NodeType item)
	{
		return nodes.ContainsKey(item.GetId());
	}

	public void CopyTo(NodeType[] array, int arrayIndex)
	{
		nodes.Values.CopyTo(array, arrayIndex);
	}

	public bool Remove(NodeType item)
	{
		return nodes.Remove(item.GetId());
	}
	
	public ICollection<NodeType> GetAllNodes()
	{
		return nodes.Values;
	}
	
	public NodeType GetNode(int x, int y)
	{
		if (x < 0) x = 0;
		if (y < 0) y = 0;
		if (x >= width) x = width - 1;
		if (y >= height) y = height - 1;

		return grid[x, y];
	}

	public int Count
	{
		get { return nodes.Count; }
	}

	public bool IsReadOnly
	{
		get { return false; }
	}
}