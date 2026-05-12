using System;
using System.Collections.Generic;
using CitosIALib.Tools;

namespace CitosIALib.Pathfinding
{
	public sealed class Voronoi<NodeT, CoordType>
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		public struct SeedData
		{
			public int SeedId;
			public int OriginNodeId;
			public bool Enabled;
		}

		private struct FrontierNode
		{
			public int NodeId;
			public int OwnerId;
			public int Cost;
		}

		private IGraph<NodeT> graph => ServiceProvider.Instance.GetService<IGraph<NodeT>>();

		private readonly ITraversalRules<NodeT> rules;

		private readonly int[] owners;
		private readonly int[] costs;

		private readonly Dictionary<int, SeedData> seeds;
		private readonly Dictionary<int, HashSet<int>> ownedNodes;

		private readonly PriorityQueue<FrontierNode, int> frontier;

		private readonly List<int> invalidatedNodesBuffer;
		private readonly HashSet<int> borderingSeedsBuffer;

		public Voronoi(ITraversalRules<NodeT> rules)
		{
			this.rules = rules;

			int nodeCount = graph.Count;

			owners = new int[nodeCount];
			costs = new int[nodeCount];

			for (int i = 0; i < nodeCount; i++)
			{
				owners[i] = -1;
				costs[i] = int.MaxValue;
			}

			seeds = new Dictionary<int, SeedData>();

			ownedNodes = new Dictionary<int, HashSet<int>>();

			frontier = new PriorityQueue<FrontierNode, int>();

			invalidatedNodesBuffer = new List<int>(128);
			borderingSeedsBuffer = new HashSet<int>();
		}

		public void AddSeed(int seedId, int originNodeId)
		{
			if (seeds.ContainsKey(seedId))
			{
				return;
			}

			if (!graph.TryGetNode(originNodeId, out NodeT originNode))
			{
				return;
			}

			if (rules.IsBlocked(originNode))
			{
				return;
			}

			SeedData seed = new SeedData
			{
				SeedId = seedId,
				OriginNodeId = originNodeId,
				Enabled = true
			};

			seeds.Add(seedId, seed);

			if (!ownedNodes.ContainsKey(seedId))
			{
				ownedNodes.Add(seedId, new HashSet<int>());
			}

			PropagateSeed(seed);
		}

		public void RemoveSeed(int seedId)
		{
			if (!seeds.TryGetValue(seedId, out SeedData seed))
			{
				return;
			}

			InvalidateSeedRegion(seedId);

			seeds.Remove(seedId);
			ownedNodes.Remove(seedId);

			RepropagateBorderingSeeds();
		}

		public void SetSeedEnabled(int seedId, bool enabled)
		{
			if (!seeds.TryGetValue(seedId, out SeedData seed))
			{
				return;
			}

			if (seed.Enabled == enabled)
			{
				return;
			}

			seed.Enabled = enabled;

			seeds[seedId] = seed;

			if (enabled)
			{
				PropagateSeed(seed);
			}
			else
			{
				InvalidateSeedRegion(seedId);

				RepropagateBorderingSeeds();
			}
		}

		private void InvalidateSeedRegion(int seedId)
		{
			if (!ownedNodes.TryGetValue(seedId, out HashSet<int> region))
			{
				return;
			}

			invalidatedNodesBuffer.Clear();
			borderingSeedsBuffer.Clear();

			foreach (int nodeId in region)
			{
				owners[nodeId] = -1;
				costs[nodeId] = int.MaxValue;

				invalidatedNodesBuffer.Add(nodeId);
			}

			region.Clear();

			for (int i = 0; i < invalidatedNodesBuffer.Count; i++)
			{
				int nodeId = invalidatedNodesBuffer[i];

				graph.TryGetNode(nodeId, out NodeT currentNode);

				ICollection<NodeT> neighbours = graph.GetNeighborsNodes(currentNode);

				foreach (NodeT neighbour in neighbours)
				{
					int neighbourId = neighbour.GetId();

					int neighbourOwner = owners[neighbourId];

					if (neighbourOwner == -1)
					{
						continue;
					}

					if (neighbourOwner == seedId)
					{
						continue;
					}

					borderingSeedsBuffer.Add(neighbourOwner);
				}
			}
		}

		private void RepropagateBorderingSeeds()
		{
			foreach (int borderingSeedId in borderingSeedsBuffer)
			{
				if (!seeds.TryGetValue(borderingSeedId, out SeedData borderingSeed))
				{
					continue;
				}

				if (!borderingSeed.Enabled)
				{
					continue;
				}

				PropagateSeed(borderingSeed);
			}
		}

		private void PropagateSeed(SeedData seed)
		{
			if (!graph.TryGetNode(seed.OriginNodeId, out NodeT originNode))
			{
				return;
			}

			frontier.Clear();

			FrontierNode start = new FrontierNode
			{
				NodeId = seed.OriginNodeId,
				OwnerId = seed.SeedId,
				Cost = 0
			};

			frontier.Enqueue(start, 0);

			while (frontier.Count > 0)
			{
				FrontierNode current = frontier.Dequeue();

				if (current.Cost >= costs[current.NodeId])
				{
					continue;
				}

				int previousOwner = owners[current.NodeId];

				if (previousOwner != -1 && previousOwner != current.OwnerId)
				{
					if (ownedNodes.TryGetValue(previousOwner, out HashSet<int> previousSet))
					{
						previousSet.Remove(current.NodeId);
					}
				}

				owners[current.NodeId] = current.OwnerId;
				costs[current.NodeId] = current.Cost;

				if (!ownedNodes.TryGetValue(current.OwnerId, out HashSet<int> set))
				{
					set = new HashSet<int>();

					ownedNodes.Add(current.OwnerId, set);
				}

				set.Add(current.NodeId);

				graph.TryGetNode(current.NodeId, out NodeT currentNode);

				ICollection<NodeT> neighbours = graph.GetNeighborsNodes(currentNode);

				foreach (NodeT neighbour in neighbours)
				{
					if (rules.IsBlocked(neighbour))
					{
						continue;
					}

					int neighbourId = neighbour.GetId();

					int traversalCost = rules.GetAdditionalCost(currentNode, neighbour);

					int newCost = current.Cost + neighbour.GetNodeCost() + traversalCost;

					if (newCost >= costs[neighbourId])
					{
						continue;
					}

					FrontierNode next = new FrontierNode
					{
						NodeId = neighbourId,
						OwnerId = current.OwnerId,
						Cost = newCost
					};

					frontier.Enqueue(next, newCost);
				}
			}
		}

		public int GetOwner(int nodeId)
		{
			return owners[nodeId];
		}

		public int GetCost(int nodeId)
		{
			return costs[nodeId];
		}

		public bool HasOwner(int nodeId)
		{
			return owners[nodeId] != -1;
		}

		public bool IsSeedEnabled(int seedId)
		{
			if (!seeds.TryGetValue(seedId, out SeedData seed))
			{
				return false;
			}

			return seed.Enabled;
		}
	}
}