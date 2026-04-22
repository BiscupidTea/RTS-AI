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

		private Dictionary<TraversalType, ITraversalRules<NodeT>> rulesMap;

		private ConcurrentDictionary<uint, FSMComponent> fsmComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, PathfindingComponent> pathfindingComponents;

		public override void Initialize()
		{
			pathfinder = new AStarPathfinder<NodeT, CoordType>();
			graph = ServiceProvider.Instance.GetService<IGraph<NodeT>>();
			rulesMap = new Dictionary<TraversalType, ITraversalRules<NodeT>>();
			
			rulesMap[TraversalType.Villager] = new VillagerRules<NodeT>();
			rulesMap[TraversalType.Builder] = new BuilderRules<NodeT>();
			rulesMap[TraversalType.Caravan] = new CaravanRules<NodeT>();
			rulesMap[TraversalType.Rabbit] = new RabbitRules<NodeT>();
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
			foreach (KeyValuePair<uint, FSMComponent> fsmComponent in fsmComponents)
			{
				uint entity = fsmComponent.Key;
				FSMComponent fsm = fsmComponent.Value;

				if (fsm.transitionTransitionsFlag != TransitionsFlags.ToMove)
					continue;

				if (!pathfindingComponents.ContainsKey(entity))
					continue;
				
				if (!movementComponents.ContainsKey(entity))
					continue;
				
				if (!positionComponents.ContainsKey(entity))
					continue;
				

				MovementComponent<CoordType> move = movementComponents[entity];
				PositionComponent<CoordType> pos = positionComponents[entity];
				PathfindingComponent pathComp = pathfindingComponents[entity];
				
				ITraversalRules<NodeT> rules;
				
				if (!rulesMap.TryGetValue(pathComp.TraversalType, out rules))
					continue;
				
				NodeT startNode = graph.GetNode((int)pos.Position.X, (int)pos.Position.Y);
				NodeT targetNode = graph.GetNode((int)move.TargetPosition.X, (int)move.TargetPosition.Y);
				
				List<NodeT> nodePath = pathfinder.FindPath(
					startNode,
					targetNode,
					graph,
					rules
				);

				List<CoordType> path = new List<CoordType>();
				
				foreach (NodeT node in nodePath)
				{
					path.Add(node.GetCoordinate());
				}
				
				if (nodePath != null && nodePath.Count > 0)
				{
					move.Path = path;
					move.CurrentPathIndex = 0;
					
					fsm.currentBehaviour = Behaviours.Move;
				}
				else
				{
					fsm.currentBehaviour = Behaviours.Idle;
				}
				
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