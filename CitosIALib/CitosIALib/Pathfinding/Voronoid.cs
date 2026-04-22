using System;
using System.Collections.Generic;
using CitosIALib.Tools;

namespace CitosIALib.Pathfinding
{
    public class Voronoi<NodeT, CoordType>
        where NodeT : INode<CoordType, NodeT>
        where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
    {
        private Dictionary<NodeT, int> owners;
        private Dictionary<NodeT, int> costs;

        public void Generate(IGraph<NodeT> graph, List<NodeT> seeds, ITraversalRules<NodeT> rules)
        {
            owners = new Dictionary<NodeT, int>();
            costs = new Dictionary<NodeT, int>();

            PriorityQueue<NodeT, int> queue = new PriorityQueue<NodeT, int>();
            
            for (int i = 0; i < seeds.Count; i++)
            {
                NodeT seed = seeds[i];

                owners[seed] = i;
                costs[seed] = 0;

                queue.Enqueue(seed, 0);
            }
            
            while (queue.Count > 0)
            {
                NodeT current = queue.Dequeue();

                foreach (NodeT neighbor in graph.GetNeighborsNodes(current))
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

                        queue.Enqueue(neighbor, newCost);
                    }
                }
            }
        }

        public int GetOwner(NodeT node)
        {
            if (owners.ContainsKey(node))
                return owners[node];

            return -1;
        }

        public int GetCost(NodeT node)
        {
            if (costs.ContainsKey(node))
                return costs[node];

            return int.MaxValue;
        }
    }
}