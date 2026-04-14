using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class PathfindingSystem<NodeType, CoordType> : ECSSystem
		where NodeType : INode<CoordType>
		where CoordType : System.IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private Pathfinder<NodeType, CoordType> pathfinder;
		private IGraph<NodeType> graph;

		private Dictionary<TraversalType, ITraversalRules<NodeType>> rulesMap;

		private ConcurrentDictionary<uint, FSMComponent> fsmComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, PathfindingComponent> pathfindingComponents;

		public override void Initialize()
		{
			pathfinder = new AStarPathfinder<NodeType, CoordType>();
			graph = ServiceProvider.Instance.GetService<IGraph<NodeType>>();
			rulesMap = new Dictionary<TraversalType, ITraversalRules<NodeType>>();
			
			rulesMap[TraversalType.Villager] = new VillagerRules<NodeType>();
			rulesMap[TraversalType.Builder] = new BuilderRules<NodeType>();
			rulesMap[TraversalType.Caravan] = new CaravanRules<NodeType>();
			rulesMap[TraversalType.Rabbit] = new RabbitRules<NodeType>();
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
				
				ITraversalRules<NodeType> rules;
				
				if (!rulesMap.TryGetValue(pathComp.TraversalType, out rules))
					continue;
				
				NodeType startNode = graph.GetNode((int)pos.Position.GetXY()[0], (int)pos.Position.GetXY()[1]);
				NodeType targetNode = graph.GetNode((int)move.TargetPosition.GetXY()[0], (int)move.TargetPosition.GetXY()[1]);
				
				List<NodeType> nodePath = pathfinder.FindPath(
					startNode,
					targetNode,
					graph,
					rules
				);

				List<CoordType> path = new List<CoordType>();
				
				foreach (NodeType node in nodePath)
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