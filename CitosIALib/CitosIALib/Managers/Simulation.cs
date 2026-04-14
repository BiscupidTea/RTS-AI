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
		private ECSManager Ecs => ServiceProvider.Instance.GetService<ECSManager>();
		private IGraph<Node<CoordinateType>> Graph => ServiceProvider.Instance.GetService<IGraph<Node<CoordinateType>>>();

		Random random;

		public Simulation(int seed)
		{
			ServiceProvider.Instance.AddService<ECSManager>(new ECSManager(4));
			ServiceProvider.Instance.AddService<IGraph<Node<CoordinateType>>>(new Grapf<Node<CoordinateType>, CoordinateType>(200, 200, 1f));

			random = new Random(seed);

			Ecs.RegisterSystem(new MovementSystem<CoordinateType>());
			Ecs.RegisterSystem(new PathfindingSystem<Node<CoordinateType>, CoordinateType>());
			Ecs.Init();
		}

		public void Dispose()
		{
			ServiceProvider.Instance.RemoveService<ECSManager>();
			ServiceProvider.Instance.RemoveService<IGraph<Node<CoordinateType>>>();
		}

		public void Init()
		{
			CreateMap();

			List<Vector2> positions = new List<Vector2>();

			for (int x = 195; x <= 200; x++)
			{
				for (int y = 195; y <= 200; y++)
				{
					positions.Add(new Vector2(x, y));
				}
			}

			Parallel.For(0, positions.Count, i =>
			{
				Vector2 pos = positions[i];
			});

			for (int i = 0; i < positions.Count; i++)
			{
				CreateVillager((int)positions[i].X, (int)positions[i].Y);
			}
		}

		private void CreateMap()
		{
			int width = 200;
			int height = 200;

			foreach (Node<CoordinateType> node in Graph)
			{
				node.SetNodeType(NodeTypeCost.Plain);
			}

			Vector2 desertCenter = new Vector2(width * 0.7f, height * 0.5f);
			float desertRadius = 50f;

			foreach (Node<CoordinateType> node in Graph)
			{
				CoordinateType coord = node.GetCoordinate();

				float dx = coord.GetXY()[0] - desertCenter.X;
				float dy = coord.GetXY()[1] - desertCenter.Y;

				float dist = (float)Math.Sqrt(dx * dx + dy * dy);

				if (dist < desertRadius + random.Next(-5, 6))
				{
					node.SetNodeType(NodeTypeCost.Sand);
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

					float dx = coord.GetXY()[0] - center.X;
					float dy = coord.GetXY()[1] - center.Y;
					float dist = (float)Math.Sqrt(dx * dx + dy * dy);

					if (dist < radius + random.Next(-2, 3))
					{
						node.SetNodeType(NodeTypeCost.Mountain);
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

					float dx = coord.GetXY()[0] - center.X;
					float dy = coord.GetXY()[1] - center.Y;
					float dist = (float)Math.Sqrt(dx * dx + dy * dy);

					if (dist < radius)
					{
						NodeTypeCost currentType = node.GetNodeType();

						if (currentType == NodeTypeCost.Plain)
						{
							node.SetNodeType(NodeTypeCost.Lagoon);
						}
					}
				}
			}
		}

		private uint CreateVillager(int spawnPositionX, int spawnPositionY)
		{
			uint entity = Ecs.CreateEntity();

			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			position.Position = Graph.GetNode(spawnPositionX, spawnPositionY).GetCoordinate();

			Ecs.AddComponent(entity, position);

			MovementComponent<CoordinateType> movement = new MovementComponent<CoordinateType>();
			movement.TargetPosition = Graph.GetNode(100, 50).GetCoordinate();
			movement.Speed = 8f;

			Ecs.AddComponent(entity, movement);

			FSMComponent fsm = new FSMComponent();
			fsm.currentBehaviour = Behaviours.Idle;
			fsm.transitionTransitionsFlag = TransitionsFlags.ToMove;

			Ecs.AddComponent(entity, fsm);

			PathfindingComponent path = new PathfindingComponent();
			path.TraversalType = TraversalType.Villager;

			Ecs.AddComponent(entity, path);

			return entity;
		}

		public void Update(float deltaTime)
		{
			Ecs.Tick(deltaTime);
		}

		public List<CoordinateType> GetEntitiesPositions()
		{
			ConcurrentDictionary<uint, PositionComponent<CoordinateType>> entityPositionComponents =
				entityPositionComponents = Ecs.GetComponents<PositionComponent<CoordinateType>>();

			List<CoordinateType> positions = new List<CoordinateType>();

			foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> pair in entityPositionComponents)
			{
				positions.Add(pair.Value.Position);
			}

			return positions;
		}
	}
}