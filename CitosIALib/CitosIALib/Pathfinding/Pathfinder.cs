using System;
using System.Collections.Generic;

namespace CitosIALib.Pathfinding
{
	public abstract class Pathfinder<NodeType, CoordType>
		where NodeType : INode<CoordType>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		public List<NodeType> FindPath(
			NodeType startNode,
			NodeType destinationNode,
			IGraph<NodeType> graph,
			ITraversalRules<NodeType> rules)
		{
			Dictionary<NodeType, (NodeType Parent, int Cost, float Heuristic)> nodes =
				new Dictionary<NodeType, (NodeType Parent, int Cost, float Heuristic)>();

			foreach (NodeType node in graph)
			{
				nodes.Add(node, (default(NodeType), int.MaxValue, 0));
			}

			List<NodeType> openList = new List<NodeType>();
			HashSet<NodeType> closedList = new HashSet<NodeType>();

			nodes[startNode] = (default(NodeType), 0, Distance(startNode, destinationNode, graph));

			openList.Add(startNode);

			while (openList.Count > 0)
			{
				NodeType currentNode = openList[0];
				int currentIndex = 0;

				for (int i = 1; i < openList.Count; i++)
				{
					float currentScore = nodes[currentNode].Cost + nodes[currentNode].Heuristic;
					float newScore = nodes[openList[i]].Cost + nodes[openList[i]].Heuristic;

					if (newScore < currentScore)
					{
						currentNode = openList[i];
						currentIndex = i;
					}
				}

				openList.RemoveAt(currentIndex);
				closedList.Add(currentNode);

				if (NodesEquals(currentNode, destinationNode))
				{
					return GeneratePath(startNode, destinationNode, nodes);
				}

				foreach (NodeType neighbor in GetNeighbors(currentNode, graph))
				{
					if (rules.IsBlocked(neighbor) || closedList.Contains(neighbor))
					{
						continue;
					}

					int newCost = nodes[currentNode].Cost +
					              MoveToNeighborCost(currentNode, neighbor, rules);

					if (newCost < nodes[neighbor].Cost)
					{
						nodes[neighbor] = (
							currentNode,
							newCost,
							Distance(neighbor, destinationNode, graph)
						);

						if (!openList.Contains(neighbor))
						{
							openList.Add(neighbor);
						}
					}
				}
			}

			return null;
		}

		private List<NodeType> GeneratePath(
			NodeType startNode,
			NodeType goalNode,
			Dictionary<NodeType, (NodeType Parent, int Cost, float Heuristic)> nodes)
		{
			List<NodeType> path = new List<NodeType>();
			NodeType currentNode = goalNode;

			while (!NodesEquals(currentNode, startNode))
			{
				path.Add(currentNode);
				currentNode = nodes[currentNode].Parent;
			}

			path.Reverse();
			return path;
		}

		protected abstract ICollection<NodeType> GetNeighbors(NodeType node, IGraph<NodeType> graph);

		protected abstract float Distance(NodeType A, NodeType B, IGraph<NodeType> graph);

		protected abstract bool NodesEquals(NodeType A, NodeType B);

		protected abstract int MoveToNeighborCost(NodeType A, NodeType B, ITraversalRules<NodeType> rules);
	}
}