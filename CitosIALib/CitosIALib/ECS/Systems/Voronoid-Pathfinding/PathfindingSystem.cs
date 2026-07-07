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

		private List<uint> entitiesExecute;
		private GridGraphComponent graph;

		public override void Initialize()
		{
			entitiesExecute = new List<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			pathfindingComponents = EcsManager.GetComponents<PathfindingComponent>();

			graphComponents = EcsManager.GetComponents<GridGraphComponent>();

			if (graph == null)
			{
				foreach (KeyValuePair<uint, GridGraphComponent> pair in graphComponents)
				{
					graph = pair.Value;
					break;
				}
			}

			nodeCoordinateComponents = EcsManager.GetComponents<NodeCoordinateComponent<CoordType>>();
			nodeTypeComponents = EcsManager.GetComponents<NodeTypeComponent>();
			nodeCostComponents = EcsManager.GetComponents<NodeCostComponent>();
			nodeNeighboursComponents = EcsManager.GetComponents<NodeNeighboursComponent>();

			entitiesExecute.Clear();

			foreach (KeyValuePair<uint, PathfindingComponent> pair in pathfindingComponents)
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					continue;
				}

				if (fsm.currentBehaviour != Behaviours.Pathing ||
				    fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				if (!movementComponents.ContainsKey(entity) ||
				    !positionComponents.ContainsKey(entity))
				{
					continue;
				}

				entitiesExecute.Add(entity);
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entitiesExecute, entity =>
			{
				PathfindingComponent pathComp = pathfindingComponents[entity];
				MovementComponent<CoordType> move = movementComponents[entity];
				PositionComponent<CoordType> position = positionComponents[entity];
				FSMComponent fsm = fsmComponents[entity];

				uint startNode = GraphUtility.SearchNearNode(graph, position.Position.X, position.Position.Y);
				uint targetNode;

				if (positionComponents.TryGetValue(move.TargetId, out PositionComponent<CoordType> targetPosition))
				{
					targetNode = GraphUtility.SearchNearNode(graph, targetPosition.Position.X, targetPosition.Position.Y);
				}
				else if (nodeCoordinateComponents.ContainsKey(move.TargetId))
				{
					targetNode = move.TargetId;
				}
				else
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
					return;
				}

				List<uint> nodePath = AStarUtility.FindPath(startNode, targetNode, graph, pathComp.TraversalType, nodeCoordinateComponents,
					nodeTypeComponents, nodeCostComponents, nodeNeighboursComponents);

				if (nodePath == null || nodePath.Count == 0)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
					return;
				}

				List<CoordType> path = new List<CoordType>(nodePath.Count);

				foreach (uint nodeEntity in nodePath)
				{
					path.Add(nodeCoordinateComponents[nodeEntity].Coordinate);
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

			entitiesExecute.Clear();
		}

		public override void Dispose()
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

			entitiesExecute = null;
		}
	}
}