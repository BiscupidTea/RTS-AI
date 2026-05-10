using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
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
			CreateVillager(199, 199);
			CreateVillager(198, 199);
			CreateVillager(197, 199);
			CreateVillager(196, 199);
			CreateVillager(195, 199);

			CreateTree(100, 50);
			CreateTree(150, 50);
			CreateTree(85, 50);
		}

		private void CreateMap()
		{
			int width = 200;
			int height = 200;

			foreach (Node<CoordinateType> node in Graph)
			{
				node.SetNodeType(NodeType.Plain);
			}

			Vector2 desertCenter = new Vector2(width * 0.7f, height * 0.5f);
			float desertRadius = 50f;

			foreach (Node<CoordinateType> node in Graph)
			{
				CoordinateType coord = node.GetCoordinate();

				float dx = coord.X - desertCenter.X;
				float dy = coord.Y - desertCenter.Y;

				float dist = (float)Math.Sqrt(dx * dx + dy * dy);

				if (dist < desertRadius + random.Next(-5, 6))
				{
					node.SetNodeType(NodeType.Sand);
				}
			}

			int mountainCount = 5;
			for (int i = 0; i < mountainCount; i++)
			{
				Vector2 center = new Vector2(
					random.Next(10, width - 10),
					random.Next(10, height - 10)
				);

				float radius = 12f + random.Next(5, 10);

				foreach (Node<CoordinateType> node in Graph)
				{
					CoordinateType coord = node.GetCoordinate();

					float dx = coord.X - center.X;
					float dy = coord.Y - center.Y;
					float dist = (float)Math.Sqrt(dx * dx + dy * dy);

					if (dist < radius + random.Next(-2, 3))
					{
						node.SetNodeType(NodeType.Mountain);
					}
				}
			}

			int lakeCount = 5;
			for (int i = 0; i < lakeCount; i++)
			{
				Vector2 center = new Vector2(
					random.Next(10, width - 10),
					random.Next(10, height - 10)
				);

				float radius = 6f + random.Next(2, 5);

				foreach (Node<CoordinateType> node in Graph)
				{
					CoordinateType coord = node.GetCoordinate();

					float dx = coord.X - center.X;
					float dy = coord.Y - center.Y;
					float dist = (float)Math.Sqrt(dx * dx + dy * dy);

					if (dist < radius)
					{
						NodeType currentType = node.GetNodeType();

						if (currentType == NodeType.Plain)
						{
							node.SetNodeType(NodeType.Lagoon);
						}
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