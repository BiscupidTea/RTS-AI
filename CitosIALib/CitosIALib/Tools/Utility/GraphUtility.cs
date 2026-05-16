using System;
using CitosIALib.ECS.Components;

namespace CitosIALib.Tools
{
	public static class GraphUtility
	{
		public static uint GetNode(GridGraphComponent graph, int x, int y)
		{
			return graph.Nodes[y * graph.Width + x];
		}

		public static bool TryGetNode(GridGraphComponent graph, int x, int y, out uint nodeId)
		{
			if (x < 0 || y < 0 || x >= graph.Width || y >= graph.Height)
			{
				nodeId = 0;
				return false;
			}

			nodeId = graph.Nodes[y * graph.Width + x];
			return true;
		}

		public static bool TryGetNode(GridGraphComponent graph, uint id, out uint nodeEntity)
		{
			if (id >= graph.Nodes.Length)
			{
				nodeEntity = 0;
				return false;
			}

			nodeEntity = graph.Nodes[id];
			return true;
		}

		public static uint SearchNearNode(GridGraphComponent graph, float x, float y)
		{
			int gridX = (int)(x / graph.NodeGap);
			int gridY = (int)(y / graph.NodeGap);

			if (gridX < 0)
			{
				gridX = 0;
			}

			if (gridY < 0)
			{
				gridY = 0;
			}

			if (gridX >= graph.Width)
			{
				gridX = graph.Width - 1;
			}

			if (gridY >= graph.Height)
			{
				gridY = graph.Height - 1;
			}

			return graph.Nodes[gridY * graph.Width + gridX];
		}

		public static int GetNodeIndex(GridGraphComponent graph, uint nodeEntity)
		{
			for (int i = 0; i < graph.Nodes.Length; i++)
			{
				if (graph.Nodes[i] == nodeEntity)
				{
					return i;
				}
			}

			return -1;
		}

		public static float GetDistanceBetweenNodes<CoordType>(NodeCoordinateComponent<CoordType> nodeA, NodeCoordinateComponent<CoordType> nodeB)
			where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>
		{
			return nodeA.Coordinate.DistanceTo(nodeB.Coordinate);
		}

		public static uint[] GetNeighbors(NodeNeighboursComponent neighboursComponent)
		{
			return neighboursComponent.Neighbours;
		}
	}
}