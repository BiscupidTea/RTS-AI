using System;
using System.Collections.Generic;

namespace CitosIALib.Pathfinding
{
	public abstract class Pathfinder<NodeT, CoordType>
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		public List<NodeT> FindPath(
			NodeT startNode,
			NodeT destinationNode,
			IGraph<NodeT> graph,
			ITraversalRules<NodeT> rules)
		{
			Dictionary<NodeT, (NodeT Parent, int Cost, float Heuristic)> nodes =
				new Dictionary<NodeT, (NodeT Parent, int Cost, float Heuristic)>();

			foreach (NodeT node in graph)
			{
				nodes.Add(node, (default(NodeT), int.MaxValue, 0));
			}

			List<NodeT> openList = new List<NodeT>();
			HashSet<NodeT> closedList = new HashSet<NodeT>();

			nodes[startNode] = (default(NodeT), 0, Distance(startNode, destinationNode, graph));

			openList.Add(startNode);

			while (openList.Count > 0)
			{
				NodeT currentNode = openList[0];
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

				foreach (NodeT neighbor in GetNeighbors(currentNode, graph))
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

		private List<NodeT> GeneratePath(
			NodeT startNode,
			NodeT goalNode,
			Dictionary<NodeT, (NodeT Parent, int Cost, float Heuristic)> nodes)
		{
			List<NodeT> path = new List<NodeT>();
			NodeT currentNode = goalNode;

			while (!NodesEquals(currentNode, startNode))
			{
				path.Add(currentNode);
				currentNode = nodes[currentNode].Parent;
			}

			path.Reverse();
			return path;
		}

		protected abstract ICollection<NodeT> GetNeighbors(NodeT node, IGraph<NodeT> graph);

		protected abstract float Distance(NodeT A, NodeT B, IGraph<NodeT> graph);

		protected abstract bool NodesEquals(NodeT A, NodeT B);

		protected abstract int MoveToNeighborCost(NodeT A, NodeT B, ITraversalRules<NodeT> rules);
	}
}