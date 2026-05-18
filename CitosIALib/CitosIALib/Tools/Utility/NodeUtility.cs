using CitosIALib.ECS.Components;

namespace CitosIALib.Tools
{
	public static class NodeUtility
	{
		public static void SetNodeType(NodeTypeComponent nodeTypeComponent, NodeBlockedComponent blockedComponent, NodeCostComponent costComponent,
			NodeType nodeType)
		{
			nodeTypeComponent.NodeType = nodeType;

			switch (nodeType)
			{
				case NodeType.Mountain:
					blockedComponent.IsBlocked = false;
					costComponent.Cost = 50;
					break;

				case NodeType.Plain:
					blockedComponent.IsBlocked = false;
					costComponent.Cost = 1;
					break;

				case NodeType.Sand:
					blockedComponent.IsBlocked = false;
					costComponent.Cost = 15;
					break;

				case NodeType.Lagoon:
					blockedComponent.IsBlocked = true;
					costComponent.Cost = 100;
					break;
			}
		}

		public static bool IsBlocked(NodeBlockedComponent blockedComponent)
		{
			return blockedComponent.IsBlocked;
		}

		public static int GetCost(NodeCostComponent costComponent)
		{
			return costComponent.Cost;
		}

		public static NodeType GetNodeType(NodeTypeComponent nodeTypeComponent)
		{
			return nodeTypeComponent.NodeType;
		}

		public static uint[] GetNeighbours(NodeNeighboursComponent neighboursComponent)
		{
			return neighboursComponent.Neighbours;
		}

		public static void SetNeighbours(NodeNeighboursComponent neighboursComponent, uint[] neighbours)
		{
			neighboursComponent.Neighbours = neighbours;
		}
	}
}