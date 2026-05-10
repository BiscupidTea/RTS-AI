using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class PathfindingSystem<NodeT, CoordType> : ECSSystem
		where NodeT : INode<CoordType, NodeT>
		where CoordType : System.IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private Pathfinder<NodeT, CoordType> pathfinder;
		private IGraph<NodeT> graph;

		private RuleMaps<NodeT, CoordType> rulesMap => ServiceProvider.Instance.GetService<RuleMaps<NodeT, CoordType>>();

		private ConcurrentDictionary<uint, FSMComponent> fsmComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, PathfindingComponent> pathfindingComponents;

		public override void Initialize()
		{
			pathfinder = new AStarPathfinder<NodeT, CoordType>();
			graph = ServiceProvider.Instance.GetService<IGraph<NodeT>>();
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			pathfindingComponents = EcsManager.GetComponents<PathfindingComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, PathfindingComponent> pathfindingPair in pathfindingComponents)
			{
				uint entity = pathfindingPair.Key;
				PathfindingComponent pathComp = pathfindingPair.Value;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
					continue;

				if (fsm.transitionTransitionsFlag != TransitionsFlags.ToMove)
					continue;

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> move))
					continue;

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> pos))
					continue;

				if (!rulesMap.Maps.TryGetValue(pathComp.TraversalType, out ITraversalRules<NodeT> rules))
					continue;

				bool hasStart = graph.TryGetNode((int)pos.Position.X, (int)pos.Position.Y, out NodeT startNode);
				bool hasTarget = graph.TryGetNode((int)move.TargetPosition.X, (int)move.TargetPosition.Y, out NodeT targetNode);

				if (!hasStart || !hasTarget)
				{
					fsm.currentBehaviour = Behaviours.Idle;
					fsm.transitionTransitionsFlag = TransitionsFlags.None;
					continue;
				}

				List<NodeT> nodePath = pathfinder.FindPath(startNode, targetNode, graph, rules);

				if (nodePath == null || nodePath.Count == 0)
				{
					fsm.currentBehaviour = Behaviours.Idle;
					fsm.transitionTransitionsFlag = TransitionsFlags.None;
					continue;
				}

				List<CoordType> path = new List<CoordType>(nodePath.Count);

				foreach (NodeT t in nodePath)
				{
					path.Add(t.GetCoordinate());
				}

				move.Path = path;
				move.CurrentPathIndex = 0;

				fsm.currentBehaviour = Behaviours.Move;
				fsm.transitionTransitionsFlag = TransitionsFlags.None;
			}
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;
			movementComponents = null;
			pathfindingComponents = null;
		}
	}
}