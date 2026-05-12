using System;
using System.Collections;
using System.Collections.Generic;

public class Graph<NodeT, CoordType> : IGraph<NodeT>
	where NodeT : INode<CoordType, NodeT>, new()
	where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
{
	public bool IsPersistance => false;

	private NodeT[,] grid;
	private NodeT[] nodesById;
	
	private int width;
	private int height;
	private float nodeGap;

	public Graph(int rows, int columns, float nodeGap)
	{
		this.width = rows;
		this.height = columns;
		this.nodeGap = nodeGap;

		grid = new NodeT[width, height];
		nodesById = new NodeT[width * height];
		
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				NodeT node = new NodeT();

				CoordType coord = new CoordType();

				coord.Set(x * nodeGap, y * nodeGap);

				int id = y * width + x;

				node.SetId(id);

				node.SetCoordinate(coord);
				node.SetBlocked(false);
				node.SetNodeCost(0);

				grid[x, y] = node;

				nodesById[id] = node;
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
		NodeT node = grid[x, y];

		if (x > 0)
		{
			node.AddNeighbour(grid[x - 1, y]);
		}

		if (x < width - 1)
		{
			node.AddNeighbour(grid[x + 1, y]);
		}

		if (y > 0)
		{
			node.AddNeighbour(grid[x, y - 1]);
		}

		if (y < height - 1)
		{
			node.AddNeighbour(grid[x, y + 1]);
		}
	}

	public ICollection<NodeT> GetNeighborsNodes(NodeT node)
	{
		return node.GetNeighbours();
	}

	public float GetDistanceBetweenNodes(NodeT A, NodeT B)
	{
		return A.GetCoordinate().DistanceTo(B.GetCoordinate());
	}

	public NodeT SearchNearNode(float x, float y)
	{
		int gridX = (int)(x / nodeGap);
		int gridY = (int)(y / nodeGap);

		if (gridX < 0) gridX = 0;
		if (gridY < 0) gridY = 0;
		if (gridX >= width) gridX = width - 1;
		if (gridY >= height) gridY = height - 1;

		return grid[gridX, gridY];
	}
	
	public NodeT GetNodeById(int id)
	{
		return nodesById[id];
	}

	public bool TryGetNode(int x, int y, out NodeT node)
	{
		if (x < 0 || y < 0 || x >= width || y >= height)
		{
			node = default(NodeT);
			return false;
		}

		node = grid[x, y];
		return true;
	}

	public bool TryGetNode(int id, out NodeT node)
	{
		if (id < 0 || id >= nodesById.Length)
		{
			node = default(NodeT);
			return false;
		}

		node = nodesById[id];
		return true;
	}

	public IEnumerator<NodeT> GetEnumerator()
	{
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				yield return grid[x, y];
			}
		}
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	public int Count => width * height;

	public bool IsReadOnly => true;

	public void Add(NodeT item)
	{
		throw new NotSupportedException("Grid graph is fixed size");
	}

	public void Clear()
	{
		throw new NotSupportedException("Grid graph cannot be cleared");
	}

	public bool Contains(NodeT item)
	{
		return true;
	}

	public void CopyTo(NodeT[] array, int arrayIndex)
	{
		foreach (NodeT node in this)
		{
			array[arrayIndex++] = node;
		}
	}

	public bool Remove(NodeT item)
	{
		throw new NotSupportedException("Cannot remove from grid graph");
	}

	public ICollection<NodeT> GetAllNodes()
	{
		List<NodeT> result = new List<NodeT>(width * height);

		foreach (NodeT node in this)
		{
			result.Add(node);
		}

		return result;
	}
}