using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.Pathfinding
{
	public static class AStarUtility
	{
		private static readonly ThreadLocal<PriorityQueue<uint, float>> openListCache = 
			new ThreadLocal<PriorityQueue<uint, float>>(() => new PriorityQueue<uint, float>());
		private static readonly ThreadLocal<Dictionary<uint, PathfinderNodeData>> nodesCache = 
			new ThreadLocal<Dictionary<uint, PathfinderNodeData>>(() => new Dictionary<uint, PathfinderNodeData>());
		private static readonly ThreadLocal<HashSet<uint>> closedListCache = 
			new ThreadLocal<HashSet<uint>>(() => new HashSet<uint>());
		
		public static List<uint> FindPath<CoordType>
       (
          uint startNode, uint destinationNode, TraversalType traversalType,
          ConcurrentDictionary<uint, NodeCoordinateComponent<CoordType>> coordinates, 
          ConcurrentDictionary<uint, NodeTypeComponent> nodeTypes,
          ConcurrentDictionary<uint, NodeCostComponent> nodeCosts, 
          ConcurrentDictionary<uint, NodeNeighboursComponent> neighbours
       )
          where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
       {
          if (!nodeTypes.TryGetValue(startNode, out NodeTypeComponent startType) ||
              !nodeTypes.TryGetValue(destinationNode, out NodeTypeComponent destinationType))
          {
             return null;
          }

          if (TraversalRulesUtility.IsBlocked(traversalType, startType.NodeType) ||
              TraversalRulesUtility.IsBlocked(traversalType, destinationType.NodeType))
          {
             return null;
          }
          
          PriorityQueue<uint, float> openList = openListCache.Value;
          Dictionary<uint, PathfinderNodeData> nodes = nodesCache.Value;
          HashSet<uint> closedList = closedListCache.Value;

          openList.Clear();
          nodes.Clear();
          closedList.Clear();
          
          PathfinderNodeData startData = new PathfinderNodeData
          {
             Parent = 0,
             Cost = 0,
             Heuristic = Distance(startNode, destinationNode, coordinates)
          };

          nodes[startNode] = startData;
          openList.Enqueue(startNode, startData.Cost + startData.Heuristic);

          while (openList.Count > 0)
          {
             uint currentNode = openList.Dequeue();
             
             if (!closedList.Add(currentNode))
             {
                continue;
             }

             if (currentNode == destinationNode)
             {
                return GeneratePath(startNode, destinationNode, nodes);
             }

             NodeNeighboursComponent neighbourComponent = neighbours[currentNode];

             foreach (uint neighbourNode in neighbourComponent.Neighbours)
             {
                if (closedList.Contains(neighbourNode))
                {
                   continue;
                }

                NodeTypeComponent nodeType = nodeTypes[neighbourNode];
                if (TraversalRulesUtility.IsBlocked(traversalType, nodeType.NodeType))
                {
                   continue;
                }

                NodeCostComponent nodeCost = nodeCosts[neighbourNode];
                int newCost = nodes[currentNode].Cost + nodeCost.Cost;

                if (!nodes.TryGetValue(neighbourNode, out PathfinderNodeData neighbourData))
                {
                   neighbourData = new PathfinderNodeData { Cost = int.MaxValue };
                }

                if (newCost < neighbourData.Cost)
                {
                   neighbourData.Parent = currentNode;
                   neighbourData.Cost = newCost;
                   neighbourData.Heuristic = Distance(neighbourNode, destinationNode, coordinates);
                   
                   nodes[neighbourNode] = neighbourData;
                   
                   openList.Enqueue(neighbourNode, neighbourData.Cost + neighbourData.Heuristic);
                }
             }
          }

          return null;
       }

		private static float Distance<CoordType>(uint a, uint b, ConcurrentDictionary<uint, NodeCoordinateComponent<CoordType>> coordinates)
			where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
		{
			CoordType coordA = coordinates[a].Coordinate;
			CoordType coordB = coordinates[b].Coordinate;

			float dx = Math.Abs(coordA.X - coordB.X);
			float dy = Math.Abs(coordA.Y - coordB.Y);

			return dx + dy;
		}

		private static List<uint> GeneratePath(uint startNode, uint goalNode, Dictionary<uint, PathfinderNodeData> nodes)
		{
			List<uint> path = new List<uint>();
			uint currentNode = goalNode;

			while (currentNode != startNode)
			{
				path.Add(currentNode);
				currentNode = nodes[currentNode].Parent;
			}

			path.Reverse();

			return path;
		}
	}
}