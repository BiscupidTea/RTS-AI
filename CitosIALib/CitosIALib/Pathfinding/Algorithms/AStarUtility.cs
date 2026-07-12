using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.Pathfinding
{
	public static class AStarUtility
	{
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
			if (!nodeTypes.TryGetValue(startNode, out NodeTypeComponent startType))
			{
				return null;
			}

			if (!nodeTypes.TryGetValue(destinationNode, out NodeTypeComponent destinationType))
			{
				return null;
			}

			if (TraversalRulesUtility.IsBlocked(traversalType, startType.NodeType))
			{
				return null;
			}

			if (TraversalRulesUtility.IsBlocked(traversalType, destinationType.NodeType))
			{
				return null;
			}

			Dictionary<uint, PathfinderNodeData> nodes = new Dictionary<uint, PathfinderNodeData>();

			List<uint> openList = new List<uint>();
			HashSet<uint> closedList = new HashSet<uint>();

			PathfinderNodeData startData = new PathfinderNodeData();

			startData.Parent = 0;
			startData.Cost = 0;
			startData.Heuristic = Distance(startNode, destinationNode, coordinates);

			nodes[startNode] = startData;

			openList.Add(startNode);
			int expandedNodes = 0;
			int maxOpenList = 0;
			while (openList.Count > 0)
			{
				if (openList.Count > maxOpenList)
				{
					maxOpenList = openList.Count;
				}
				
				expandedNodes++;
				uint currentNode =
					openList[0];

				int currentIndex = 0;

				for (int i = 1; i < openList.Count; i++)
				{
					PathfinderNodeData currentData = nodes[currentNode];
					PathfinderNodeData compareData = nodes[openList[i]];

					float currentScore = currentData.Cost + currentData.Heuristic;
					float compareScore = compareData.Cost + compareData.Heuristic;

					if (compareScore < currentScore)
					{
						currentNode = openList[i];
						currentIndex = i;
					}
				}

				openList.RemoveAt(currentIndex);
				closedList.Add(currentNode);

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

					PathfinderNodeData neighbourData;

					if (!nodes.TryGetValue(neighbourNode, out neighbourData))
					{
						neighbourData = new PathfinderNodeData();

						neighbourData.Parent = 0;
						neighbourData.Cost = int.MaxValue;
						neighbourData.Heuristic = 0;

						nodes[neighbourNode] = neighbourData;
					}

					if (newCost < neighbourData.Cost)
					{
						neighbourData.Parent = currentNode;
						neighbourData.Cost = newCost;
						neighbourData.Heuristic = Distance(neighbourNode, destinationNode, coordinates);
						nodes[neighbourNode] = neighbourData;

						if (!openList.Contains(neighbourNode))
						{
							openList.Add(neighbourNode);
						}
					}

				}
			}
			
			Log.LogMessage($"Expanded nodes: {expandedNodes}");
			Log.LogMessage($"Max open list: {maxOpenList}");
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