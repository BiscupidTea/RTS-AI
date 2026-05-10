using System;
using System.Collections.Generic;
using CitosIALib.Tools;

namespace CitosIALib.Pathfinding
{
	public sealed class Voronoi<NodeT, CoordType>
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		public struct VoronoiSeed
		{
			public int Id;
			public NodeT OriginNode;
		}

		private readonly IGraph<NodeT> graph;

		private readonly ITraversalRules<NodeT> rules;

		private readonly int[] owners;
		private readonly int[] costs;

		private readonly HashSet<int>[] ownedNodes;

		private readonly PriorityQueue<NodeT, int> frontier;

		public Voronoi(IGraph<NodeT> graph, ITraversalRules<NodeT> rules)
		{
			this.graph = graph;
			this.rules = rules;

			int nodeCount = graph.Count;

			owners = new int[nodeCount];
			costs = new int[nodeCount];

			ownedNodes = new HashSet<int>[nodeCount];
			frontier = new PriorityQueue<NodeT, int>();

			for (int i = 0; i < nodeCount; i++)
			{
				owners[i] = -1;
				costs[i] = int.MaxValue;
			}
		}

		public void Generate(IEnumerable<VoronoiSeed> seeds)
		{
			Clear();

			foreach (VoronoiSeed seed in seeds)
			{
				NodeT origin = seed.OriginNode;

				if (origin == null)
				{
					continue;
				}
				
				if (rules.IsBlocked(origin))
				{
					continue;
				}

				int nodeId = origin.GetId();
				
				owners[nodeId] = seed.Id;
				costs[nodeId] = 0;

				if (ownedNodes[seed.Id] == null)
				{
					ownedNodes[seed.Id] = new HashSet<int>();
				}

				ownedNodes[seed.Id].Add(nodeId);

				frontier.Enqueue(origin, 0);
			}

			ProcessFrontier();
		}

		private void ProcessFrontier()
		{
			while (frontier.Count > 0)
			{
				NodeT current = frontier.Dequeue();

				int currentId = current.GetId();

				int currentOwner = owners[currentId];

				int currentCost = costs[currentId];

				ICollection<NodeT> neighbours = graph.GetNeighborsNodes(current);

				foreach (NodeT neighbour in neighbours)
				{
					if (rules.IsBlocked(neighbour))
					{
						continue;
					}

					int neighbourId = neighbour.GetId();

					int traversalCost = rules.GetAdditionalCost(current, neighbour);

					int newCost = currentCost + neighbour.GetNodeCost() + traversalCost;

					if (newCost >= costs[neighbourId])
					{
						continue;
					}

					int previousOwner = owners[neighbourId];

					if (previousOwner != -1)
					{
						ownedNodes[previousOwner].Remove(neighbourId);
					}

					owners[neighbourId] = currentOwner;

					costs[neighbourId] = newCost;

					if (ownedNodes[currentOwner] == null)
					{
						ownedNodes[currentOwner] = new HashSet<int>();
					}

					ownedNodes[currentOwner].Add(neighbourId);

					frontier.Enqueue(neighbour, newCost);
				}
			}
		}

		private void Clear()
		{
			frontier.Clear();

			for (int i = 0; i < owners.Length; i++)
			{
				owners[i] = -1;
				costs[i] = int.MaxValue;
			}

			for (int i = 0; i < ownedNodes.Length; i++)
			{
				HashSet<int> set = ownedNodes[i];

				if (set != null)
				{
					set.Clear();
				}
			}
		}

		public int GetOwner(NodeT node)
		{
			return owners[node.GetId()];
		}

		public int GetCost(NodeT node)
		{
			return costs[node.GetId()];
		}
	}
}