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
		
		public static int SearchNearNodeIndex(GridGraphComponent graph, float x, float y)
		{
			int gridX = (int)(x / graph.NodeGap);
			int gridY = (int)(y / graph.NodeGap);

			if (gridX < 0)
			{
				gridX = 0;
			}
			else if (gridX >= graph.Width)
			{
				gridX = graph.Width - 1;
			}

			if (gridY < 0)
			{
				gridY = 0;
			}
			else if (gridY >= graph.Height)
			{
				gridY = graph.Height - 1;
			}

			return gridY * graph.Width + gridX;
		}

		public static int GetNeighbourIndices(GridGraphComponent graph, int index, Span<int> neighbours)
		{
			int width = graph.Width;
			int height = graph.Height;

			int x = index % width;
			int y = index / width;

			int count = 0;

			if (x > 0)
			{
				neighbours[count++] = index - 1;
			}

			if (x < width - 1)
			{
				neighbours[count++] = index + 1;
			}

			if (y > 0)
			{
				neighbours[count++] = index - width;
			}

			if (y < height - 1)
			{
				neighbours[count++] = index + width;
			}

			return count;
		}
	}
}