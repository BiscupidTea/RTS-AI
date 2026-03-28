namespace CitosIALib.Pathfinding
{
	public class VoronoiSystem<NodeType, CoordType>
		where NodeType : INode<CoordType>
		where CoordType : IEquatable<CoordType>, ICoordType<float>, new()
	{
		private Dictionary<NodeType, int> owners;
		private Dictionary<NodeType, int> costs;

		public void Generate(IGraph<NodeType> graph, List<NodeType> seeds, ITraversalRules<NodeType> rules)
		{
			owners = new Dictionary<NodeType, int>();
			costs = new Dictionary<NodeType, int>();

			Queue<NodeType> queue = new Queue<NodeType>();
			
			for (int i = 0; i < seeds.Count; i++)
			{
				NodeType seed = seeds[i];
				owners[seed] = i;
				costs[seed] = 0;
				queue.Enqueue(seed);
			}
			
			while (queue.Count > 0)
			{
				NodeType current = queue.Dequeue();

				foreach (NodeType neighbor in graph.GetNeighborsNodes(current.GetId()))
				{
					if (rules.IsBlocked(neighbor))
						continue;

					int newCost = costs[current]
					              + neighbor.GetNodeCost()
					              + rules.GetAdditionalCost(current, neighbor);

					if (!costs.ContainsKey(neighbor) || newCost < costs[neighbor])
					{
						costs[neighbor] = newCost;
						owners[neighbor] = owners[current];
						queue.Enqueue(neighbor);
					}
				}
			}
		}

		public int GetOwner(NodeType node)
		{
			if (owners.ContainsKey(node))
				return owners[node];

			return -1;
		}
	}
}