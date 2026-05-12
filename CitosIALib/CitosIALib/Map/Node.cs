using System;
using System.Collections.Generic;

namespace CitosIALib.Map
{
	public class Node<Coordinate> : INode<Coordinate, Node<Coordinate>>
		where Coordinate : IEquatable<Coordinate>
	{
		private uint id;
		private Coordinate coordinate;

		private bool isBlocked;
		private int nodeCost;

		private readonly List<Node<Coordinate>> neighbours;

		private NodeType nodeType;

		public Node()
		{
			neighbours = new List<Node<Coordinate>>(4);
		}

		public void Init(Coordinate coordinate)
		{
			this.coordinate = coordinate;
		}

		public void SetCoordinate(Coordinate coordinate)
		{
			this.coordinate = coordinate;
		}

		public Coordinate GetCoordinate()
		{
			return coordinate;
		}

		public void AddNeighbour(Node<Coordinate> node)
		{
			neighbours.Add(node);
		}

		public List<Node<Coordinate>> GetNeighbours()
		{
			return neighbours;
		}

		public uint GetId()
		{
			return id;
		}

		public void SetId(uint id)
		{
			this.id = id;
		}

		public bool GetBlocked()
		{
			return isBlocked;
		}

		public void SetBlocked(bool state)
		{
			isBlocked = state;
		}

		public int GetNodeCost()
		{
			return nodeCost;
		}

		public void SetNodeCost(int cost)
		{
			nodeCost = cost;
		}

		public void SetNodeType(NodeType nodeType)
		{
			this.nodeType = nodeType;

			switch (nodeType)
			{
				case NodeType.Mountain:
					isBlocked = false;
					nodeCost = 50;
					break;

				case NodeType.Plain:
					isBlocked = false;
					nodeCost = 1;
					break;

				case NodeType.Sand:
					isBlocked = false;
					nodeCost = 15;
					break;

				case NodeType.Lagoon:
					isBlocked = true;
					nodeCost = 100;
					break;
			}
		}

		public NodeType GetNodeType()
		{
			return nodeType;
		}
	}
}