using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class PathfindingSystem<CoordType> : ECSSystem
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, PathfindingComponent> pathfindingComponents;

		private ConcurrentDictionary<uint, GridGraphComponent> graphComponents;

		private ConcurrentDictionary<uint, NodeCoordinateComponent<CoordType>> nodeCoordinateComponents;
		private ConcurrentDictionary<uint, NodeTypeComponent> nodeTypeComponents;
		private ConcurrentDictionary<uint, NodeCostComponent> nodeCostComponents;
		private ConcurrentDictionary<uint, NodeNeighboursComponent> nodeNeighboursComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			pathfindingComponents = EcsManager.GetComponents<PathfindingComponent>();

			graphComponents = EcsManager.GetComponents<GridGraphComponent>();

			nodeCoordinateComponents = EcsManager.GetComponents<NodeCoordinateComponent<CoordType>>();
			nodeTypeComponents = EcsManager.GetComponents<NodeTypeComponent>();
			nodeCostComponents = EcsManager.GetComponents<NodeCostComponent>();
			nodeNeighboursComponents = EcsManager.GetComponents<NodeNeighboursComponent>();
		}

		public override void Execute(float deltaTime)
		{
			GridGraphComponent graph = null;

			foreach (KeyValuePair<uint, GridGraphComponent> graphPair in graphComponents)
			{
				graph = graphPair.Value;
				break;
			}

			if (graph == null)
			{
				return;
			}

			Parallel.ForEach(pathfindingComponents, pathfindingPair =>
			{
				uint entity = pathfindingPair.Key;
				PathfindingComponent pathComp = pathfindingPair.Value;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Pathing ||
				    fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> move))
				{
					return;
				}

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> position))
				{
					return;
				}

				uint startNode = GraphUtility.SearchNearNode(
					graph,
					position.Position.X,
					position.Position.Y);

				uint targetNode;

				if (positionComponents.TryGetValue(move.TargetId, out PositionComponent<CoordType> targetPosition))
				{
					targetNode = GraphUtility.SearchNearNode(
						graph,
						targetPosition.Position.X,
						targetPosition.Position.Y);
				}
				else if (nodeCoordinateComponents.TryGetValue(move.TargetId, out NodeCoordinateComponent<CoordType> nodeCoordinate))
				{
					targetNode = move.TargetId;
				}
				else
				{
					Log.LogMessage("Target not found: " + move.TargetId);

					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;

					return;
				}

				List<uint> nodePath = AStarUtility.FindPath(
					startNode,
					targetNode,
					graph,
					pathComp.TraversalType,
					nodeCoordinateComponents,
					nodeTypeComponents,
					nodeCostComponents,
					nodeNeighboursComponents);

				if (nodePath == null || nodePath.Count == 0)
				{
					Log.LogMessage("path not finded");

					fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;

					return;
				}

				List<CoordType> path = new List<CoordType>(nodePath.Count);

				foreach (uint nodeEntity in nodePath)
				{
					NodeCoordinateComponent<CoordType> coordinate =
						nodeCoordinateComponents[nodeEntity];

					path.Add(coordinate.Coordinate);
				}

				move.Path = path;
				move.CurrentPathIndex = 0;

				fsm.transitionTransitionsFlag = TransitionsFlags.ToMove;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;

			movementComponents = null;
			positionComponents = null;
			pathfindingComponents = null;

			graphComponents = null;

			nodeCoordinateComponents = null;
			nodeTypeComponents = null;
			nodeCostComponents = null;
			nodeNeighboursComponents = null;
		}
		
		public override void Dispose()
		{
		}
	}
}