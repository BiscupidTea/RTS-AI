using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.ECS.Systems;
using CitosIALib.Events;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.Base
{
	[Serializable]
	public class Simulation : IDisposable
	{
		public ECSManager Ecs => ServiceProvider.Instance.GetService<ECSManager>();
		private EventBus eventBus => ServiceProvider.Instance.GetService<EventBus>();
		private uint graphEntity;

		private static float NEIGHBOR_RADIUS = 1.2f;
		private static float MAX_OFFSET = 0.25f;

		private static float SEPARATION_WEIGHT = 1.0f;
		private static float COHESION_WEIGHT = 0.25f;
		private static float ALIGNMENT_WEIGHT = 0.25f;
		private static float DIRECTION_WEIGHT = 1.0f;

		public Simulation(int seed)
		{
			Log.LogMessage("Start Services");
			ServiceProvider.Instance.AddService<EventBus>(new EventBus());
			ServiceProvider.Instance.AddService<ECSManager>(new ECSManager(4));

			eventBus.Subscribe<EntityDestroyedEvent>(OnEntityDestroyed);

			Log.LogMessage("Create Graph");
			graphEntity = CreateGraph(200, 200, 1f);
			BuildNeighbours(graphEntity);

			Log.LogMessage("Register ECS Systems");
			Ecs.RegisterSystem(new DependencySystem());
			Ecs.RegisterSystem(new DestroySystem());
			Ecs.RegisterSystem(new FSMSystem());

			Ecs.RegisterSystem(new ResourceSystem());
			Ecs.RegisterSystem(new TransferResourcesSystem());

			Ecs.RegisterSystem(new VillagerDecisionSystem());
			Ecs.RegisterSystem(new ResourceGatherSystem());
			Ecs.RegisterSystem(new ResourceReservationSystem<CoordinateType>());

			Ecs.RegisterSystem(new CaravanDecisionSystem());
			Ecs.RegisterSystem(new DeliverySystem());

			Ecs.RegisterSystem(new BuilderDecisionSystem());
			Ecs.RegisterSystem(new ConstructionReservationSystem<CoordinateType>());
			Ecs.RegisterSystem(new ConstructionBuildSystem());
			Ecs.RegisterSystem(new BuildingSystem());
			
			Ecs.RegisterSystem(new AlarmSystem());

			Ecs.RegisterSystem(new VoronoiBuildSystem<CoordinateType>());
			Ecs.RegisterSystem(new VoronoiTargetSystem<CoordinateType>());

			Ecs.RegisterSystem(new PathfindingSystem<CoordinateType>());
			Ecs.RegisterSystem(new MovementSystem<CoordinateType>());
			Ecs.RegisterSystem(new FlockingSystem<CoordinateType>());

			Ecs.Init();
		}

		public void Dispose()
		{
			eventBus.Unsubscribe<EntityDestroyedEvent>(OnEntityDestroyed);

			ServiceProvider.Instance.RemoveService<ECSManager>();
			ServiceProvider.Instance.RemoveService<EventBus>();
		}

		public void Init()
		{
			Log.LogMessage("Create Map");
			CreateMap();

			Log.LogMessage("Create Voronoi Maps");
			CreateVoronoiMap(TraversalType.Villager, VoronoiGroup.Wood);
			CreateVoronoiMap(TraversalType.Villager, VoronoiGroup.Gold);
			CreateVoronoiMap(TraversalType.Villager, VoronoiGroup.Food);
			
			CreateVoronoiMap(TraversalType.Builder, VoronoiGroup.Construction);
			
			CreateVoronoiMap(TraversalType.Villager, VoronoiGroup.Shelter);
			CreateVoronoiMap(TraversalType.Builder, VoronoiGroup.Shelter);
			CreateVoronoiMap(TraversalType.Caravan, VoronoiGroup.Shelter);

			Log.LogMessage("Create Entities");

			int centerX = 100;
			int centerY = 100;

			CreateAlarm(3);

			uint townCenterId = CreateTownCenter(centerX, centerY);

			CreateVillager(centerX + 1, centerY, townCenterId);
			CreateVillager(centerX + 1, centerY - 1, townCenterId);
			CreateVillager(centerX + 1, centerY + 1, townCenterId);
			CreateVillager(centerX - 1, centerY, townCenterId);
			CreateVillager(centerX - 1, centerY - 1, townCenterId);
			CreateVillager(centerX - 1, centerY + 1, townCenterId);
			CreateVillager(centerX, centerY + 1, townCenterId);
			CreateVillager(centerX, centerY - 1, townCenterId);

			CreateCaravan(centerX, centerY - 2, townCenterId);

			CreateBuilder(centerX, centerY + 2, townCenterId);

			CreateForest();
			CreateGoldMines();
			CreateFishInLagoonBorders();
		}

		#region Map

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

		private void BuildNeighbours(uint graphEntityComp)
		{
			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntityComp);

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

			ApplyRadialTerrain(40, 100, 30f, NodeType.Mountain);
			ApplyRadialTerrain(100, 40, 20f, NodeType.Lagoon);
			ApplyRadialTerrain(100, 160, 30f, NodeType.Sand);
		}

		private void ApplyRadialTerrain(int centerX, int centerY, float radius, NodeType type)
		{
			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			foreach (uint nodeEntity in graph.Nodes)
			{
				NodeCoordinateComponent<CoordinateType> coordinate =
					Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);

				CoordinateType coord = coordinate.Coordinate;

				float dx = coord.X - centerX;
				float dy = coord.Y - centerY;

				float dist = (float)Math.Sqrt(dx * dx + dy * dy);

				if (dist > radius)
				{
					continue;
				}

				NodeTypeComponent nodeType = Ecs.GetComponent<NodeTypeComponent>(nodeEntity);
				NodeBlockedComponent blocked = Ecs.GetComponent<NodeBlockedComponent>(nodeEntity);
				NodeCostComponent cost = Ecs.GetComponent<NodeCostComponent>(nodeEntity);

				NodeUtility.SetNodeType(nodeType, blocked, cost, type);
			}
		}

		private uint CreateVoronoiMap(TraversalType traversalType, VoronoiGroup group)
		{
			uint entity = Ecs.CreateEntity();

			VoronoiMapComponent map = new VoronoiMapComponent();

			map.Key = new VoronoiKey
			{
				TraversalType = traversalType,
				Group = group,
			};

			map.IsDirty = true;

			Ecs.AddComponent(entity, map);

			return entity;
		}

		#endregion

		#region Entities

		public void CreateVillager(int spawnPositionX, int spawnPositionY, uint townCenter)
		{
			uint entity = Ecs.CreateEntity();
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Villager));

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, spawnPositionX, spawnPositionY, out uint nodeEntity))
			{
				return;
			}

			NodeCoordinateComponent<CoordinateType> nodeCoordinate = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);

			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(nodeCoordinate));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateMovement(8f));
			Ecs.AddComponent(entity,
				EcsEntityComponent.CreateFlocking(NEIGHBOR_RADIUS, MAX_OFFSET, SEPARATION_WEIGHT, COHESION_WEIGHT, ALIGNMENT_WEIGHT,
					DIRECTION_WEIGHT));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateFSM(Behaviours.Idle));

			Ecs.AddComponent(entity, EcsEntityComponent.CreatePathfinding(TraversalType.Villager));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateVoronoiRequest(TraversalType.Villager, VoronoiGroup.None));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateJob(townCenter, JobType.None));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateShelterComponent());
			
			Ecs.AddComponent(entity, EcsEntityComponent.CreateTransfer(entity, townCenter));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateInventory(0, 0, 15, 15, 15, 15));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateGatherComponent());
		}

		public void CreateCaravan(int spawnPositionX, int spawnPositionY, uint townCenter)
		{
			uint entity = Ecs.CreateEntity();
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Caravan));

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, spawnPositionX, spawnPositionY, out uint nodeEntity))
			{
				return;
			}

			NodeCoordinateComponent<CoordinateType> nodeCoordinate = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);

			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(nodeCoordinate));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateMovement(10f));
			Ecs.AddComponent(entity,
				EcsEntityComponent.CreateFlocking(NEIGHBOR_RADIUS, MAX_OFFSET, SEPARATION_WEIGHT, COHESION_WEIGHT, ALIGNMENT_WEIGHT,
					DIRECTION_WEIGHT));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateFSM(Behaviours.Idle));

			Ecs.AddComponent(entity, EcsEntityComponent.CreatePathfinding(TraversalType.Caravan));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateVoronoiRequest(TraversalType.Villager, VoronoiGroup.None));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateJob(townCenter, JobType.DeliverResources));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateShelterComponent());
			
			Ecs.AddComponent(entity, EcsEntityComponent.CreateTransfer(entity, townCenter));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateInventory(0, 0, 0, 30, 30, 30));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateCaravanComponent());
		}

		public void CreateBuilder(int spawnPositionX, int spawnPositionY, uint townCenter)
		{
			uint entity = Ecs.CreateEntity();
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Builder));

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, spawnPositionX, spawnPositionY, out uint nodeEntity))
			{
				return;
			}

			NodeCoordinateComponent<CoordinateType> nodeCoordinate = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);

			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(nodeCoordinate));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateMovement(6f));
			Ecs.AddComponent(entity,
				EcsEntityComponent.CreateFlocking(NEIGHBOR_RADIUS, MAX_OFFSET, SEPARATION_WEIGHT, COHESION_WEIGHT, ALIGNMENT_WEIGHT,
					DIRECTION_WEIGHT));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateFSM(Behaviours.Idle));

			Ecs.AddComponent(entity, EcsEntityComponent.CreatePathfinding(TraversalType.Builder));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateVoronoiRequest(TraversalType.Builder, VoronoiGroup.Construction));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateJob(townCenter, JobType.Build));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateShelterComponent());
			
			Ecs.AddComponent(entity, EcsEntityComponent.CreateTransfer(entity, townCenter));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateInventory(20, 20, 20, 20, 20, 20));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateBuilderComponent(0.5f));
		}

		#endregion

		#region Buildings

		private uint CreateTownCenter(int x, int y)
		{
			uint entity = Ecs.CreateEntity();
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.TownCenter));

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(node);
			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(coord));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateInventory(200, 200, 200, int.MaxValue, int.MaxValue, int.MaxValue));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Shelter, true));
			return entity;
		}

		public uint CreateTower(int x, int y)
		{
			uint entity = Ecs.CreateEntity();
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Tower));

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(node);
			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(coord));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Shelter, true));
			return entity;
		}

		private uint CreateConstructionSite(int x, int y)
		{
			uint entity = Ecs.CreateEntity();
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.ConstructionSite));

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);
			if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(node);
			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(coord));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Construction, true));

			List<ReservationSlot> slots = new List<ReservationSlot>(4);
			TryAddSlotResources(x, y, graph, slots);
			Ecs.AddComponent(entity, EcsEntityComponent.CreateConstructionSite(EcsEntityComponent.CreateSlots(slots)));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateConstructionProgress(75, 40));

			return entity;
		}

		public bool TryCreateConstructionSite(int x, int y)
		{
			if (HasBlockingEntityAtPosition(x, y))
			{
				return false;
			}

			CreateConstructionSite(x, y);
			return true;
		}

		private bool HasBlockingEntityAtPosition(int x, int y)
		{
			ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions = Ecs.GetComponents<PositionComponent<CoordinateType>>();
			ConcurrentDictionary<uint, EntityTypeComponent> types = Ecs.GetComponents<EntityTypeComponent>();

			foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> pair in positions)
			{
				uint entity = pair.Key;

				if (!types.TryGetValue(entity, out EntityTypeComponent type))
				{
					continue;
				}

				EntityType entityType = type.EntityType;

				if (entityType != EntityType.Tree &&
				    entityType != EntityType.GoldMine &&
				    entityType != EntityType.TownCenter &&
				    entityType != EntityType.Tower &&
				    entityType != EntityType.ConstructionSite)
				{
					continue;
				}

				CoordinateType position = pair.Value.Position;

				if ((int)position.X != x || (int)position.Y != y)
				{
					continue;
				}

				return true;
			}

			return false;
		}
		
		public void CreateAlarm(float shelteredTime)
		{
			uint entity = Ecs.CreateEntity();
			
			AlarmComponent component = new AlarmComponent();

			component.Active = false;

			component.ShelteredTime = shelteredTime;
			component.CurrentShelteredTimer = 0f;

			component.TotalUnits = 0;
			component.ShelteredUnits = 0;
			component.UnitsCollected = false;

			Ecs.AddComponent(entity, component);
		}

		#endregion

		#region Resources

		private uint CreateTree(int x, int y)
		{
			uint entity = Ecs.CreateEntity();
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Tree));

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);
			if (!GraphUtility.TryGetNode(graph, x, y, out uint centerNode))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(centerNode);
			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(coord));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Wood, true));
			List<ReservationSlot> slots = new List<ReservationSlot>(4);
			TryAddSlotResources(x, y, graph, slots);
			Ecs.AddComponent(entity, EcsEntityComponent.CreateResourceSource(EcsEntityComponent.CreateSlots(slots)));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateResourceAmount(false, 30));

			return entity;
		}

		private uint CreateDeadTree(int x, int y)
		{
			uint entity = Ecs.CreateEntity();
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.DeadTree));

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);
			if (!GraphUtility.TryGetNode(graph, x, y, out uint centerNode))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(centerNode);

			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(coord));

			return entity;
		}

		private uint CreateFish(uint lagoonNode)
		{
			uint entity = Ecs.CreateEntity();
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Fish));

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(lagoonNode);
			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(coord));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateDependency(lagoonNode, true));

			Ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Food, true));
			List<ReservationSlot> slots = new List<ReservationSlot>(4);
			TryAddFishSlots(lagoonNode, slots);

			Ecs.AddComponent(entity, EcsEntityComponent.CreateResourceSource(EcsEntityComponent.CreateSlots(slots)));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateResourceAmount(true, 0));
			return entity;
		}

		private uint CreateGoldMine(int x, int y)
		{
			uint entity = Ecs.CreateEntity();

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, x, y, out uint centerNode))
			{
				return entity;
			}

			Ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Gold, true));
			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(centerNode);
			Ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(coord));
			List<ReservationSlot> slots = new List<ReservationSlot>(4);
			TryAddSlotResources(x, y, graph, slots);
			Ecs.AddComponent(entity, EcsEntityComponent.CreateResourceSource(EcsEntityComponent.CreateSlots(slots)));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateResourceAmount(false, 30));
			Ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.GoldMine));
			return entity;
		}

		private void CreateForest()
		{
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

		private void CreateGoldMines()
		{
			CreateGoldMine(70, 70);
			CreateGoldMine(74, 73);
			CreateGoldMine(78, 76);

			CreateGoldMine(140, 120);
			CreateGoldMine(144, 124);
			CreateGoldMine(148, 127);

			CreateGoldMine(120, 170);
			CreateGoldMine(124, 173);
			CreateGoldMine(128, 176);
		}

		private void CreateFishInLagoonBorders()
		{
			GridGraphComponent graph =
				Ecs.GetComponent<GridGraphComponent>(graphEntity);

			for (int y = 0; y < graph.Height; y++)
			{
				for (int x = 0; x < graph.Width; x++)
				{
					if (!GraphUtility.TryGetNode(graph, x, y, out uint nodeEntity))
					{
						continue;
					}

					NodeTypeComponent nodeType =
						Ecs.GetComponent<NodeTypeComponent>(nodeEntity);

					if (nodeType.NodeType != NodeType.Lagoon)
					{
						continue;
					}

					if (!IsLagoonBorder(graph, x, y))
					{
						continue;
					}

					CreateFish(nodeEntity);
				}
			}
		}

		private void TryAddSlotResources(int x, int y, GridGraphComponent graph, List<ReservationSlot> slots)
		{
			TrySlot(x + 1, y);
			TrySlot(x - 1, y);
			TrySlot(x, y + 1);
			TrySlot(x, y - 1);

			void TrySlot(int sx, int sy)
			{
				if (!GraphUtility.TryGetNode(graph, sx, sy, out uint node))
				{
					return;
				}

				NodeTypeComponent nodeType = Ecs.GetComponent<NodeTypeComponent>(node);

				if (TraversalRulesUtility.IsBlocked(TraversalType.Villager, nodeType.NodeType))
				{
					return;
				}

				ReservationSlot slot = new ReservationSlot();
				slot.NodeId = node;
				slot.WorkerId = 0;

				slots.Add(slot);
			}
		}

		private bool IsLagoonBorder(GridGraphComponent graph, int x, int y)
		{
			return IsGround(x + 1, y) ||
			       IsGround(x - 1, y) ||
			       IsGround(x, y + 1) ||
			       IsGround(x, y - 1);

			bool IsGround(int nx, int ny)
			{
				if (!GraphUtility.TryGetNode(graph, nx, ny, out uint neighbour))
				{
					return false;
				}

				NodeTypeComponent neighbourType =
					Ecs.GetComponent<NodeTypeComponent>(neighbour);

				return neighbourType.NodeType != NodeType.Lagoon;
			}
		}

		private void TryAddFishSlots(uint lagoonNode, List<ReservationSlot> slots)
		{
			NodeCoordinateComponent<CoordinateType> coord =
				Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(lagoonNode);

			GridGraphComponent graph =
				Ecs.GetComponent<GridGraphComponent>(graphEntity);

			int x = (int)coord.Coordinate.X;
			int y = (int)coord.Coordinate.Y;

			TrySlot(x + 1, y);
			TrySlot(x - 1, y);
			TrySlot(x, y + 1);
			TrySlot(x, y - 1);

			void TrySlot(int sx, int sy)
			{
				if (!GraphUtility.TryGetNode(graph, sx, sy, out uint node))
				{
					return;
				}

				NodeTypeComponent nodeType =
					Ecs.GetComponent<NodeTypeComponent>(node);

				if (nodeType.NodeType == NodeType.Lagoon)
				{
					return;
				}

				if (TraversalRulesUtility.IsBlocked(
					    TraversalType.Villager,
					    nodeType.NodeType))
				{
					return;
				}

				ReservationSlot slot = new ReservationSlot();

				slot.NodeId = node;
				slot.WorkerId = 0;

				slots.Add(slot);
			}
		}

		private void OnEntityDestroyed(in EntityDestroyedEvent data)
		{
			switch (data.EntityType)
			{
				case EntityType.ConstructionSite:
					CreateTower((int)data.Position.X, (int)data.Position.Y);
					break;

				case EntityType.Tree:
					CreateDeadTree((int)data.Position.X, (int)data.Position.Y);
					break;
			}
		}

		#endregion

		#region Actions

		public void AssignJob(uint entity, JobType jobType)
		{
			if (!Ecs.TryGetComponent(entity, out JobComponent job))
			{
				return;
			}

			if (!Ecs.TryGetComponent(entity, out VoronoiRequestComponent request))
			{
				return;
			}

			job.Profession = jobType;
			job.CurrentAction = jobType;

			switch (jobType)
			{
				case JobType.ChopWood:
					request.Group = VoronoiGroup.Wood;
					break;

				case JobType.MineGold:
					request.Group = VoronoiGroup.Gold;
					break;

				case JobType.Fish:
					request.Group = VoronoiGroup.Food;
					break;
			}


			Ecs.GetComponent<FSMComponent>(entity).transitionTransitionsFlag = TransitionsFlags.ToSearch;
		}

		public void CreateUnit(EntityType entityToCreate, uint townCenterId)
		{
			if (!Ecs.TryGetComponent(townCenterId, out EntityTypeComponent type))
			{
				return;
			}

			if (type.EntityType != EntityType.TownCenter)
			{
				return;
			}

			if (!Ecs.TryGetComponent(townCenterId, out InventoryComponent inventory))
			{
				return;
			}

			if (!Ecs.TryGetComponent(townCenterId, out PositionComponent<CoordinateType> position))
			{
				return;
			}
			
			if (!UnitCreationValue.TryConsumeResources(entityToCreate, inventory))
			{
				return;
			}

			if (!TryFindSpawnPosition((int)position.Position.X, (int)position.Position.Y, out int spawnPositionX, out int spawnPositionY))
			{
				return;
			}

			switch (entityToCreate)
			{
				case EntityType.Villager:
					CreateVillager(spawnPositionX, spawnPositionY, townCenterId);
					break;

				case EntityType.Builder:
					CreateBuilder(spawnPositionX, spawnPositionY, townCenterId);
					break;

				case EntityType.Caravan:
					CreateCaravan(spawnPositionX, spawnPositionY, townCenterId);
					break;

				default:
					return;
			}

			return;

			bool TryFindSpawnPosition(int centerX, int centerY, out int spawnX, out int spawnY)
			{
				GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

				int[,] offsets =
				{
					{ 1, 0 },
					{ -1, 0 },
					{ 0, 1 },
					{ 0, -1 }
				};

				for (int i = 0; i < offsets.GetLength(0); i++)
				{
					int x = centerX + offsets[i, 0];
					int y = centerY + offsets[i, 1];

					if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
					{
						continue;
					}

					NodeTypeComponent nodeType = Ecs.GetComponent<NodeTypeComponent>(node);

					if (TraversalRulesUtility.IsBlocked(TraversalType.Villager, nodeType.NodeType))
					{
						continue;
					}

					if (HasBlockingEntityAtPosition(x, y))
					{
						continue;
					}

					spawnX = x;
					spawnY = y;
					return true;
				}

				spawnX = 0;
				spawnY = 0;
				return false;
			}
		}
		
		public uint GetEntityAtPosition(int x, int y)
		{
			ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions = Ecs.GetComponents<PositionComponent<CoordinateType>>();
			ConcurrentDictionary<uint, EntityTypeComponent> types = Ecs.GetComponents<EntityTypeComponent>();

			foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> pair in positions)
			{
				uint entity = pair.Key;

				if (!types.TryGetValue(entity, out EntityTypeComponent type))
				{
					continue;
				}

				switch (type.EntityType)
				{
					case EntityType.Villager:
					case EntityType.Builder:
					case EntityType.Caravan:
					case EntityType.TownCenter:
					case EntityType.Tower:
						break;

					default:
						continue;
				}

				CoordinateType position = pair.Value.Position;
				if ((int)position.X == x && (int)position.Y == y)
				{
					return entity;
				}
			}

			return 0;
		}
		
		public void SetAlarm(bool enabled)
		{
			ConcurrentDictionary<uint, AlarmComponent> alarms = Ecs.GetComponents<AlarmComponent>();

			foreach (KeyValuePair<uint, AlarmComponent> pair in alarms)
			{
				AlarmComponent alarm = pair.Value;

				alarm.Active = enabled;
				alarm.CurrentShelteredTimer = 0f;
				alarm.TotalUnits = 0;
				alarm.ShelteredUnits = 0;
			}
		}
		
		#endregion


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