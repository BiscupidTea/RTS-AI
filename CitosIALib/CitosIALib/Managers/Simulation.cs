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

		private uint graphEntity;

		public Simulation(int seed)
		{
			Log.LogMessage("Start Services");
			ServiceProvider.Instance.AddService<ECSManager>(new ECSManager(4));

			Log.LogMessage("Create Graph");
			graphEntity = CreateGraph(200, 200, 1f);
			BuildNeighbours(graphEntity);

			Log.LogMessage("Register ECS Systems");
			Ecs.RegisterSystem(new VoronoiBuildSystem<CoordinateType>());
			Ecs.RegisterSystem(new VoronoiTargetSystem<CoordinateType>());
			Ecs.RegisterSystem(new ResourceReservationSystem<CoordinateType>());
			Ecs.RegisterSystem(new PathfindingSystem<CoordinateType>());
			Ecs.RegisterSystem(new MovementSystem<CoordinateType>());

			Ecs.Init();
		}

		public void Dispose()
		{
			ServiceProvider.Instance.RemoveService<ECSManager>();
		}

		public void Init()
		{
			Log.LogMessage("Create Map");
			CreateMap();

			Log.LogMessage("Create Voronoid Maps");
			CreateVoronoiMap(TraversalType.Villager, EntityType.Tree);
			CreateVoronoiMap(TraversalType.Villager, NodeType.Lagoon);

			Log.LogMessage("Create Entities");
			int centerX = 100;
			int centerY = 100;

			CreateTownCenter(centerX, centerY);

			CreateVillager(centerX + 1, centerY);
			CreateVillager(centerX + 1, centerY - 1);
			CreateVillager(centerX + 1, centerY + 1);
			CreateVillager(centerX - 1, centerY);
			CreateVillager(centerX - 1, centerY - 1);
			CreateVillager(centerX - 1, centerY + 1);
			CreateVillager(centerX, centerY + 1);
			CreateVillager(centerX, centerY - 1);
			
			CreateForest();
		}

		private uint CreateGraph(int width, int height, float nodeGap)
		{
			uint graph = Ecs.CreateEntity();

			GridGraphComponent graphComponent = new GridGraphComponent();

			graphComponent.Width = width;
			graphComponent.Height = height;
			graphComponent.NodeGap = nodeGap;
			graphComponent.Nodes = new uint[width * height];

			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					uint nodeEntity = Ecs.CreateEntity();

					NodeCoordinateComponent<CoordinateType> coordinate = new NodeCoordinateComponent<CoordinateType>();
					CoordinateType coord = new CoordinateType();
					coord.Set(x * nodeGap, y * nodeGap);
					coordinate.Coordinate = coord;
					Ecs.AddComponent(nodeEntity, coordinate);

					NodeBlockedComponent blocked = new NodeBlockedComponent();
					blocked.IsBlocked = false;
					Ecs.AddComponent(nodeEntity, blocked);

					NodeCostComponent cost = new NodeCostComponent();
					cost.Cost = 1;
					Ecs.AddComponent(nodeEntity, cost);

					NodeTypeComponent type = new NodeTypeComponent();
					type.NodeType = NodeType.Plain;
					Ecs.AddComponent(nodeEntity, type);

					NodeIndexComponent index = new NodeIndexComponent();
					index.Index = y * width + x;
					Ecs.AddComponent(nodeEntity, index);

					graphComponent.Nodes[y * width + x] = nodeEntity;
				}
			}

			Ecs.AddComponent(graph, graphComponent);
			return graph;
		}

		private void BuildNeighbours(uint graphEntity)
		{
			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			for (int y = 0; y < graph.Height; y++)
			{
				for (int x = 0; x < graph.Width; x++)
				{
					uint nodeEntity = GraphUtility.GetNode(graph, x, y);

					List<uint> neighbours = new List<uint>(4);

					AddNeighbour(x - 1, y);
					AddNeighbour(x + 1, y);
					AddNeighbour(x, y - 1);
					AddNeighbour(x, y + 1);

					NodeNeighboursComponent component = new NodeNeighboursComponent();
					component.Neighbours = neighbours.ToArray();
					Ecs.AddComponent(nodeEntity, component);

					void AddNeighbour(int nx, int ny)
					{
						if (!GraphUtility.TryGetNode(graph, nx, ny, out uint neighbour))
						{
							return;
						}

						neighbours.Add(neighbour);
					}
				}
			}
		}

		private void CreateMap()
		{
			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			foreach (uint nodeEntity in graph.Nodes)
			{
				NodeTypeComponent type = Ecs.GetComponent<NodeTypeComponent>(nodeEntity);
				NodeBlockedComponent blocked = Ecs.GetComponent<NodeBlockedComponent>(nodeEntity);
				NodeCostComponent cost = Ecs.GetComponent<NodeCostComponent>(nodeEntity);
				NodeUtility.SetNodeType(type, blocked, cost, NodeType.Plain);
			}

			Vector2 mountainCenter = new Vector2(40, 100);
			float mountainRadius = 30f;

			Vector2 lakeCenter = new Vector2(100, 40);
			float lakeRadius = 20f;

			Vector2 desertCenter = new Vector2(100, 160);
			float desertRadius = 30f;

			foreach (uint nodeEntity in graph.Nodes)
			{
				NodeCoordinateComponent<CoordinateType> coordinate = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);
				NodeTypeComponent type = Ecs.GetComponent<NodeTypeComponent>(nodeEntity);
				NodeBlockedComponent blocked = Ecs.GetComponent<NodeBlockedComponent>(nodeEntity);
				NodeCostComponent cost = Ecs.GetComponent<NodeCostComponent>(nodeEntity);
				CoordinateType coord = coordinate.Coordinate;

				float mountainDx = coord.X - mountainCenter.X;
				float mountainDy = coord.Y - mountainCenter.Y;
				float mountainDist = (float)Math.Sqrt(mountainDx * mountainDx + mountainDy * mountainDy);

				if (mountainDist < mountainRadius)
				{
					NodeUtility.SetNodeType(type, blocked, cost, NodeType.Mountain);
				}

				float lakeDx = coord.X - lakeCenter.X;
				float lakeDy = coord.Y - lakeCenter.Y;
				float lakeDist = (float)Math.Sqrt(lakeDx * lakeDx + lakeDy * lakeDy);

				if (lakeDist < lakeRadius)
				{
					NodeUtility.SetNodeType(type, blocked, cost, NodeType.Lagoon);
				}

				float desertDx = coord.X - desertCenter.X;
				float desertDy = coord.Y - desertCenter.Y;
				float desertDist = (float)Math.Sqrt(desertDx * desertDx + desertDy * desertDy);

				if (desertDist < desertRadius)
				{
					NodeUtility.SetNodeType(type, blocked, cost, NodeType.Sand);
				}
			}

			ClearArea(30, 100, 3, NodeType.Mountain);
			ClearArea(170, 100, 3, NodeType.Plain);
			ClearArea(100, 30, 3, NodeType.Plain);
			ClearArea(100, 170, 3, NodeType.Sand);
		}

		private void ClearArea(int centerX, int centerY, int radius, NodeType nodeType)
		{
			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			for (int x = centerX - radius; x <= centerX + radius; x++)
			{
				for (int y = centerY - radius; y <= centerY + radius; y++)
				{
					if (!GraphUtility.TryGetNode(graph, x, y, out uint nodeEntity))
					{
						continue;
					}

					NodeTypeComponent type = Ecs.GetComponent<NodeTypeComponent>(nodeEntity);
					NodeBlockedComponent blocked = Ecs.GetComponent<NodeBlockedComponent>(nodeEntity);
					NodeCostComponent cost = Ecs.GetComponent<NodeCostComponent>(nodeEntity);
					NodeUtility.SetNodeType(type, blocked, cost, nodeType);
				}
			}
		}

		private uint CreateVillager(int spawnPositionX, int spawnPositionY)
		{
			uint entity = Ecs.CreateEntity();
			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, spawnPositionX, spawnPositionY, out uint nodeEntity))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> nodeCoordinate = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);
			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			position.Position = nodeCoordinate.Coordinate;
			Ecs.AddComponent(entity, position);

			MovementComponent<CoordinateType> movement = new MovementComponent<CoordinateType>();
			movement.Speed = 8f;
			Ecs.AddComponent(entity, movement);

			FSMComponent fsm = new FSMComponent();
			fsm.currentBehaviour = Behaviours.Search;
			fsm.transitionTransitionsFlag = TransitionsFlags.None;
			Ecs.AddComponent(entity, fsm);

			PathfindingComponent path = new PathfindingComponent();
			path.TraversalType = TraversalType.Villager;
			Ecs.AddComponent(entity, path);

			VoronoiRequestComponent voronoiRequest = new VoronoiRequestComponent();
			voronoiRequest.Mode = VoronoiMode.Entity;
			voronoiRequest.TargetEntityType = EntityType.Tree;
			voronoiRequest.TargetNodeType = default;
			voronoiRequest.TraversalType = TraversalType.Villager;
			Ecs.AddComponent(entity, voronoiRequest);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = EntityType.Villager;
			Ecs.AddComponent(entity, typeComponent);

			return entity;
		}

		private uint CreateTree(int spawnPositionX, int spawnPositionY)
		{
			uint entity = Ecs.CreateEntity();

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, spawnPositionX, spawnPositionY, out uint centerNodeEntity))
			{
				return entity;
			}

			VoronoiSeedComponent seed = new VoronoiSeedComponent();
			seed.Enabled = true;
			Ecs.AddComponent(entity, seed);

			NodeCoordinateComponent<CoordinateType> centerCoordinate = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(centerNodeEntity);
			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			position.Position = centerCoordinate.Coordinate;
			Ecs.AddComponent(entity, position);

			ResourceSourceComponent resource = new ResourceSourceComponent();
			List<ResourceSlot> slots = new List<ResourceSlot>(4);
			TryAddSlot(spawnPositionX, spawnPositionY + 1);
			TryAddSlot(spawnPositionX, spawnPositionY - 1);
			TryAddSlot(spawnPositionX + 1, spawnPositionY);
			TryAddSlot(spawnPositionX - 1, spawnPositionY);
			resource.Slots = slots.ToArray();
			Ecs.AddComponent(entity, resource);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = EntityType.Tree;
			Ecs.AddComponent(entity, typeComponent);
			return entity;

			void TryAddSlot(int x, int y)
			{
				if (!GraphUtility.TryGetNode(graph, x, y, out uint slotNodeEntity))
				{
					return;
				}

				NodeTypeComponent nodeType =
					Ecs.GetComponent<NodeTypeComponent>(slotNodeEntity);

				if (TraversalRulesUtility.IsBlocked(
					    TraversalType.Villager,
					    nodeType.NodeType))
				{
					return;
				}

				ResourceSlot slot = new ResourceSlot();
				slot.NodeId = slotNodeEntity;
				slot.WorkerId = 0;

				slots.Add(slot);
			}
		}

		private uint CreateTownCenter(int spawnPositionX, int spawnPositionY)
		{
			uint entity = Ecs.CreateEntity();

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, spawnPositionX, spawnPositionY, out uint nodeEntity))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> nodeCoordinate = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);
			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			position.Position = nodeCoordinate.Coordinate;
			Ecs.AddComponent(entity, position);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = EntityType.TownCenter;
			Ecs.AddComponent(entity, typeComponent);

			return entity;
		}
		
		private void CreateForest()
		{
			// West forest
			CreateTree(22, 92);
			CreateTree(24, 96);
			CreateTree(26, 101);
			CreateTree(28, 105);
			CreateTree(31, 109);
			CreateTree(34, 104);
			CreateTree(36, 99);
			CreateTree(33, 94);
			CreateTree(29, 90);
			CreateTree(25, 88);
			CreateTree(38, 108);
			CreateTree(40, 103);
			CreateTree(42, 97);
			CreateTree(39, 92);

// East forest
			CreateTree(160, 90);
			CreateTree(163, 94);
			CreateTree(166, 99);
			CreateTree(169, 103);
			CreateTree(172, 107);
			CreateTree(176, 104);
			CreateTree(178, 99);
			CreateTree(174, 94);
			CreateTree(170, 89);
			CreateTree(165, 87);
			CreateTree(181, 108);
			CreateTree(184, 103);
			CreateTree(186, 97);
			CreateTree(182, 92);

// North forest
			CreateTree(92, 22);
			CreateTree(96, 24);
			CreateTree(101, 26);
			CreateTree(105, 29);
			CreateTree(109, 32);
			CreateTree(104, 35);
			CreateTree(99, 37);
			CreateTree(94, 34);
			CreateTree(89, 30);
			CreateTree(87, 25);
			CreateTree(108, 39);
			CreateTree(103, 42);
			CreateTree(97, 44);
			CreateTree(92, 40);

// South forest
			CreateTree(90, 160);
			CreateTree(94, 163);
			CreateTree(99, 166);
			CreateTree(103, 169);
			CreateTree(107, 172);
			CreateTree(104, 176);
			CreateTree(99, 179);
			CreateTree(94, 175);
			CreateTree(89, 171);
			CreateTree(87, 166);
			CreateTree(108, 181);
			CreateTree(103, 184);
			CreateTree(97, 186);
			CreateTree(92, 182);
		}

		private uint CreateVoronoiMap(TraversalType traversalType, EntityType targetEntityType)
		{
			uint entity = Ecs.CreateEntity();

			VoronoiMapComponent map = new VoronoiMapComponent();

			map.Key = new VoronoiKey
			{
				TraversalType = traversalType,
				TargetEntityType = targetEntityType,
				TargetNodeType = default,
				Mode = VoronoiMode.Entity
			};

			map.IsDirty = true;
			map.Owners = null;

			Ecs.AddComponent(entity, map);

			return entity;
		}

		private uint CreateVoronoiMap(TraversalType traversalType, NodeType nodeType)
		{
			uint entity = Ecs.CreateEntity();

			VoronoiMapComponent map = new VoronoiMapComponent();

			map.Key = new VoronoiKey
			{
				TraversalType = traversalType,
				TargetEntityType = default,
				TargetNodeType = nodeType,
				Mode = VoronoiMode.Node
			};

			map.IsDirty = true;
			map.Owners = null;

			Ecs.AddComponent(entity, map);

			return entity;
		}

		public void Update(float deltaTime)
		{
			Ecs.Tick(deltaTime);
		}

		public void GetEntitiesPositions(EntityType type, List<CoordinateType> result)
		{
			result.Clear();

			ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions = Ecs.GetComponents<PositionComponent<CoordinateType>>();
			ConcurrentDictionary<uint, EntityTypeComponent> types = Ecs.GetComponents<EntityTypeComponent>();

			foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> kvp in positions)
			{
				uint entityId = kvp.Key;

				if (!types.TryGetValue(entityId, out EntityTypeComponent entityType))
				{
					continue;
				}

				if (entityType.EntityType != type)
				{
					continue;
				}

				result.Add(kvp.Value.Position);
			}
		}
	}
}