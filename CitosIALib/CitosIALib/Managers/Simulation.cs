using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;
using CitosIALib.Agents;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.ECS.Systems;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib
{
	[Serializable]
	public class Simulation : IDisposable
	{
		public ECSManager Ecs => ServiceProvider.Instance.GetService<ECSManager>();
		private IGraph<Node<CoordinateType>> Graph => ServiceProvider.Instance.GetService<IGraph<Node<CoordinateType>>>();

		Random random;

		public Simulation(int seed)
		{
			Log.LogMessage("Start Services");
			ServiceProvider.Instance.AddService<ECSManager>(new ECSManager(4));
			ServiceProvider.Instance.AddService<IGraph<Node<CoordinateType>>>(
				new Graph<Node<CoordinateType>, CoordinateType>(200, 200, 1f));
			ServiceProvider.Instance.AddService<RuleMaps<Node<CoordinateType>, CoordinateType>>(new RuleMaps<Node<CoordinateType>, CoordinateType>());
			ServiceProvider.Instance.AddService<VoronoiRegistry<Node<CoordinateType>, CoordinateType>>(
				new VoronoiRegistry<Node<CoordinateType>, CoordinateType>());

			random = new Random(seed);

			Log.LogMessage("Register ECS Systems");
			//Ecs.RegisterSystem(new DecisionSystem());
			Ecs.RegisterSystem(new MovementSystem<CoordinateType>());
			//Ecs.RegisterSystem(new FlockingSystem<CoordinateType>());
			Ecs.RegisterSystem(new PathfindingSystem<Node<CoordinateType>, CoordinateType>());
			Ecs.RegisterSystem(new VoronoiSystem<Node<CoordinateType>, CoordinateType>());
			Ecs.Init();
		}

		public void Dispose()
		{
			ServiceProvider.Instance.RemoveService<ECSManager>();
			ServiceProvider.Instance.RemoveService<IGraph<Node<CoordinateType>>>();
		}

		public void Init()
		{
			Log.LogMessage("Create Map");
			CreateMap();
			
			Log.LogMessage("Create Entities");

			int centerX = 100;
			int centerY = 100;


			CreateTownCenter(centerX, centerY);
			
			CreateVillager(centerX + 1, centerY);
			CreateVillager(centerX - 1, centerY);
			CreateVillager(centerX, centerY + 1);
			CreateVillager(centerX, centerY - 1);
			
			CreateTree(30, 100);
			CreateTree(170, 100);
			CreateTree(100, 30);
			CreateTree(100, 170);
		}

		private void CreateMap()
		{
			int width = 200;
			int height = 200;

			foreach (Node<CoordinateType> node in Graph)
			{
				node.SetNodeType(NodeType.Plain);
			}
			
			Vector2 mountainCenter = new Vector2(40, 100);
			float mountainRadius = 30f;
			
			Vector2 lakeCenter = new Vector2(100, 40);
			float lakeRadius = 20f;
			
			Vector2 desertCenter = new Vector2(100, 160);
			float desertRadius = 30f;

			foreach (Node<CoordinateType> node in Graph)
			{
				CoordinateType coord = node.GetCoordinate();

				float mountainDx = coord.X - mountainCenter.X;
				float mountainDy = coord.Y - mountainCenter.Y;
				float mountainDist = (float)Math.Sqrt(
					mountainDx * mountainDx +
					mountainDy * mountainDy);

				if (mountainDist < mountainRadius)
				{
					node.SetNodeType(NodeType.Mountain);
				}

				float lakeDx = coord.X - lakeCenter.X;
				float lakeDy = coord.Y - lakeCenter.Y;
				float lakeDist = (float)Math.Sqrt(
					lakeDx * lakeDx +
					lakeDy * lakeDy);

				if (lakeDist < lakeRadius)
				{
					node.SetNodeType(NodeType.Lagoon);
				}

				float desertDx = coord.X - desertCenter.X;
				float desertDy = coord.Y - desertCenter.Y;
				float desertDist = (float)Math.Sqrt(
					desertDx * desertDx +
					desertDy * desertDy);

				if (desertDist < desertRadius)
				{
					node.SetNodeType(NodeType.Sand);
				}
			}
			
			ClearArea(30, 100, 3, NodeType.Mountain);
			ClearArea(170, 100, 3, NodeType.Plain);
			ClearArea(100, 30, 3, NodeType.Plain);
			ClearArea(100, 170, 3, NodeType.Sand);
		}
		
		private void ClearArea(int centerX, int centerY, int radius, NodeType nodeType)
		{
			for (int x = centerX - radius; x <= centerX + radius; x++)
			{
				for (int y = centerY - radius; y <= centerY + radius; y++)
				{
					Node<CoordinateType> node;
					if (Graph.TryGetNode(x, y, out node))
					{
						node.SetNodeType(nodeType);
					}
				}
			}
		}

		private uint CreateVillager(int spawnPositionX, int spawnPositionY)
		{
			uint entity = Ecs.CreateEntity();

			Node<CoordinateType> node;

			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			if (Graph.TryGetNode(spawnPositionX, spawnPositionY, out node))
			{
				position.Position = node.GetCoordinate();
			}

			Ecs.AddComponent(entity, position);

			MovementComponent<CoordinateType> movement = new MovementComponent<CoordinateType>();
			movement.Speed = 8f;
			movement.TraversalType = TraversalType.Villager;
			Ecs.AddComponent(entity, movement);

			FSMComponent fsm = new FSMComponent();
			fsm.currentBehaviour = Behaviours.Search;
			fsm.transitionTransitionsFlag = TransitionsFlags.None;
			Ecs.AddComponent(entity, fsm);

			PathfindingComponent path = new PathfindingComponent();
			path.TraversalType = TraversalType.Villager;
			Ecs.AddComponent(entity, path);
			
			VoronoiComponent voronoi = new VoronoiComponent();
			voronoi.SearchEntity = true;
			voronoi.TargetEntityType = EntityType.Tree;
			Ecs.AddComponent(entity, voronoi);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = EntityType.Villager;
			Ecs.AddComponent(entity, typeComponent);

			return entity;
		}

		private uint CreateTree(int spawnPositionX, int spawnPositionY)
		{
			uint entity = Ecs.CreateEntity();

			Node<CoordinateType> node;

			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			if (Graph.TryGetNode(spawnPositionX, spawnPositionY, out node))
			{
				position.Position = node.GetCoordinate();
			}

			Ecs.AddComponent(entity, position);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = EntityType.Tree;
			Ecs.AddComponent(entity, typeComponent);

			return entity;
		}
		
		private uint CreateTownCenter(int spawnPositionX, int spawnPositionY)
		{
			uint entity = Ecs.CreateEntity();

			Node<CoordinateType> node;

			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			if (Graph.TryGetNode(spawnPositionX, spawnPositionY, out node))
			{
				position.Position = node.GetCoordinate();
			}

			Ecs.AddComponent(entity, position);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = EntityType.TownCenter;
			Ecs.AddComponent(entity, typeComponent);

			return entity;
		}

		public void Update(float deltaTime)
		{
			Ecs.Tick(deltaTime);
		}

		public void GetEntitiesPositions(EntityType type, List<CoordinateType> result)
		{
			result.Clear();

			ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions =
				Ecs.GetComponents<PositionComponent<CoordinateType>>();

			ConcurrentDictionary<uint, EntityTypeComponent> types =
				Ecs.GetComponents<EntityTypeComponent>();

			foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> kvp in positions)
			{
				uint entityId = kvp.Key;

				EntityTypeComponent entityTypeComponent;
				if (!types.TryGetValue(entityId, out entityTypeComponent))
				{
					continue;
				}

				if (entityTypeComponent.EntityType != type)
				{
					continue;
				}

				result.Add(kvp.Value.Position);
			}
		}
	}
}