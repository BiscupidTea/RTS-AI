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

namespace CitosIALib
{
	[Serializable]
	public class Simulation : IDisposable
	{
		public ECSManager Ecs => ServiceProvider.Instance.GetService<ECSManager>();
		private EventBus eventBus => ServiceProvider.Instance.GetService<EventBus>();
		private uint graphEntity;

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

			Ecs.RegisterSystem(new CaravanDecisionSystem());
			Ecs.RegisterSystem(new DeliverySystem());

			Ecs.RegisterSystem(new VoronoiBuildSystem<CoordinateType>());
			Ecs.RegisterSystem(new VoronoiTargetSystem<CoordinateType>());

			Ecs.RegisterSystem(new PathfindingSystem<CoordinateType>());
			Ecs.RegisterSystem(new MovementSystem<CoordinateType>());
			Ecs.RegisterSystem(new ResourceReservationSystem<CoordinateType>());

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
			CreateVoronoiMap(TraversalType.Villager, EntityType.Tree);
			CreateVoronoiMap(TraversalType.Villager, EntityType.GoldMine);
			CreateVoronoiMap(TraversalType.Villager, EntityType.Fish);

			Log.LogMessage("Create Entities");

			int centerX = 100;
			int centerY = 100;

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

		private uint CreateVoronoiMap(TraversalType traversalType, EntityType targetEntityType)
		{
			uint entity = Ecs.CreateEntity();

			VoronoiMapComponent map = new VoronoiMapComponent();

			map.Key = new VoronoiKey
			{
				TraversalType = traversalType,
				TargetEntityType = targetEntityType,
			};

			map.IsDirty = true;

			Ecs.AddComponent(entity, map);

			return entity;
		}

		#endregion

		#region Entities

		//Entities
		private void CreatBaseTownCenterEntity(int spawnPositionX, int spawnPositionY, uint townCenter, uint entity, EntityType entityType,
			TraversalType traversalType, float movementSpeed, JobType profession)
		{
			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, spawnPositionX, spawnPositionY, out uint nodeEntity))
			{
				return;
			}

			NodeCoordinateComponent<CoordinateType> nodeCoordinate = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);
			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			position.Position = nodeCoordinate.Coordinate;
			Ecs.AddComponent(entity, position);

			MovementComponent<CoordinateType> movement = new MovementComponent<CoordinateType>();
			movement.Speed = movementSpeed;
			Ecs.AddComponent(entity, movement);

			FSMComponent fsm = new FSMComponent();
			fsm.currentBehaviour = Behaviours.Idle;
			Ecs.AddComponent(entity, fsm);

			PathfindingComponent path = new PathfindingComponent();
			path.TraversalType = traversalType;
			Ecs.AddComponent(entity, path);

			VoronoiRequestComponent request = new VoronoiRequestComponent();
			request.TargetEntityType = EntityType.None;
			request.TraversalType = traversalType;
			Ecs.AddComponent(entity, request);

			JobComponent job = new JobComponent();
			job.Profession = profession;
			job.CurrentAction = profession;
			job.TownCenter = townCenter;
			Ecs.AddComponent(entity, job);

			TransferResourcesComponent transfer = new TransferResourcesComponent();
			transfer.SourceInventoryEntity = entity;
			transfer.TargetInventoryEntity = townCenter;
			transfer.TransferAll = true;
			transfer.ResourceType = ResourceType.None;
			Ecs.AddComponent(entity, transfer);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = entityType;
			Ecs.AddComponent(entity, typeComponent);
		}

		private void CreateVillager(int spawnPositionX, int spawnPositionY, uint townCenter)
		{
			uint entity = Ecs.CreateEntity();

			CreatBaseTownCenterEntity(spawnPositionX, spawnPositionY, townCenter, entity, EntityType.Villager, TraversalType.Villager, 8f,
				JobType.None);

			InventoryComponent inventory = new InventoryComponent();
			inventory.Wood = 0;
			inventory.Gold = 0;
			inventory.Food = 15;
			inventory.MaxWood = 15;
			inventory.MaxGold = 15;
			inventory.MaxFood = 15;
			Ecs.AddComponent(entity, inventory);

			GatherComponent gather = new GatherComponent();
			gather.TargetResourceEntity = 0;
			gather.ReservedSlotNode = 0;
			gather.GatherTimer = 0f;
			gather.GatheredSinceLastMeal = 0;
			Ecs.AddComponent(entity, gather);
		}

		private void CreateCaravan(int spawnPositionX, int spawnPositionY, uint townCenter)
		{
			uint entity = Ecs.CreateEntity();

			CreatBaseTownCenterEntity(spawnPositionX, spawnPositionY, townCenter, entity, EntityType.Caravan, TraversalType.Caravan, 10f,
				JobType.DeliverResources);

			InventoryComponent inventory = new InventoryComponent();
			inventory.Wood = 0;
			inventory.Gold = 0;
			inventory.Food = 0;
			inventory.MaxWood = 30;
			inventory.MaxGold = 30;
			inventory.MaxFood = 30;
			Ecs.AddComponent(entity, inventory);

			CaravanComponent caravan = new CaravanComponent();
			caravan.CurrentRequestEntity = 0;
			Ecs.AddComponent(entity, caravan);

			TransferResourcesComponent transfer = new TransferResourcesComponent();
			transfer.SourceInventoryEntity = 0;
			transfer.TargetInventoryEntity = 0;
			transfer.TransferAll = false;
			transfer.Amount = 0;
			transfer.ResourceType = ResourceType.None;
			Ecs.AddComponent(entity, transfer);
		}

		private void CreateBuilder(int spawnPositionX, int spawnPositionY, uint townCenter)
		{
			uint entity = Ecs.CreateEntity();

			CreatBaseTownCenterEntity(spawnPositionX, spawnPositionY, townCenter, entity, EntityType.Builder, TraversalType.Builder, 6f,
				JobType.Build);
		}

		//Buildings
		private uint CreateTownCenter(int x, int y)
		{
			uint entity = Ecs.CreateEntity();

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);
			if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(node);
			PositionComponent<CoordinateType> pos = new PositionComponent<CoordinateType>();
			pos.Position = coord.Coordinate;
			Ecs.AddComponent(entity, pos);

			InventoryComponent inventory = new InventoryComponent();
			inventory.Wood = 0;
			inventory.Gold = 0;
			inventory.Food = 200;
			inventory.MaxWood = int.MaxValue;
			inventory.MaxGold = int.MaxValue;
			inventory.MaxFood = int.MaxValue;
			Ecs.AddComponent(entity, inventory);

			EntityTypeComponent type = new EntityTypeComponent();
			type.EntityType = EntityType.TownCenter;
			Ecs.AddComponent(entity, type);

			return entity;
		}

		public uint CreateTower(int x, int y)
		{
			uint entity = Ecs.CreateEntity();

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);
			if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(node);
			PositionComponent<CoordinateType> pos = new PositionComponent<CoordinateType>();
			pos.Position = coord.Coordinate;
			Ecs.AddComponent(entity, pos);

			EntityTypeComponent type = new EntityTypeComponent();
			type.EntityType = EntityType.Tower;
			Ecs.AddComponent(entity, type);

			return entity;
		}
		
		private uint CreateConstructionSite(int x, int y)
		{
			uint entity = Ecs.CreateEntity();

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);
			if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(node);
			PositionComponent<CoordinateType> pos = new PositionComponent<CoordinateType>();
			pos.Position = coord.Coordinate;
			Ecs.AddComponent(entity, pos);

			EntityTypeComponent type = new EntityTypeComponent();

			type.EntityType = EntityType.ConstructionSite;
			Ecs.AddComponent(entity, type);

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


		//Resources
		private uint CreateTree(int x, int y)
		{
			uint entity = Ecs.CreateEntity();

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, x, y, out uint centerNode))
			{
				return entity;
			}

			VoronoiSeedComponent seed = new VoronoiSeedComponent();
			seed.Enabled = true;
			Ecs.AddComponent(entity, seed);

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(centerNode);
			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			position.Position = coord.Coordinate;
			Ecs.AddComponent(entity, position);

			ResourceSourceComponent resource = new ResourceSourceComponent();
			List<ResourceSlot> slots = new List<ResourceSlot>(4);
			TryAddSlotResources(x, y, graph, slots);
			resource.Slots = slots.ToArray();
			Ecs.AddComponent(entity, resource);

			ResourceAmountComponent amount = new ResourceAmountComponent();
			amount.Infinite = false;
			amount.CurrentAmount = 30;
			Ecs.AddComponent(entity, amount);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = EntityType.Tree;
			Ecs.AddComponent(entity, typeComponent);

			return entity;
		}
		
		private uint CreateDeadTree(int x, int y)
		{
			uint entity = Ecs.CreateEntity();

			GridGraphComponent graph = Ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, x, y, out uint centerNode))
			{
				return entity;
			}

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(centerNode);
			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			position.Position = coord.Coordinate;
			Ecs.AddComponent(entity, position);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = EntityType.DeadTree;
			Ecs.AddComponent(entity, typeComponent);

			return entity;
		}

		private uint CreateFish(uint lagoonNode)
		{
			uint entity = Ecs.CreateEntity();

			NodeCoordinateComponent<CoordinateType> coord =
				Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(lagoonNode);

			PositionComponent<CoordinateType> position =
				new PositionComponent<CoordinateType>();

			position.Position = coord.Coordinate;

			Ecs.AddComponent(entity, position);

			EntityTypeComponent type =
				new EntityTypeComponent();

			type.EntityType = EntityType.Fish;

			Ecs.AddComponent(entity, type);

			VoronoiSeedComponent seed =
				new VoronoiSeedComponent();

			seed.Enabled = true;

			Ecs.AddComponent(entity, seed);

			EntityDependencyComponent dependency =
				new EntityDependencyComponent();

			dependency.ParentEntityId = lagoonNode;
			dependency.DestroyWithParent = true;

			Ecs.AddComponent(entity, dependency);

			ResourceSourceComponent resource =
				new ResourceSourceComponent();

			List<ResourceSlot> slots =
				new List<ResourceSlot>(4);

			TryAddFishSlots(lagoonNode, slots);

			resource.Slots = slots.ToArray();

			Ecs.AddComponent(entity, resource);

			ResourceAmountComponent amount =
				new ResourceAmountComponent();

			amount.Infinite = true;

			Ecs.AddComponent(entity, amount);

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

			VoronoiSeedComponent seed = new VoronoiSeedComponent();
			seed.Enabled = true;
			Ecs.AddComponent(entity, seed);

			NodeCoordinateComponent<CoordinateType> coord = Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(centerNode);
			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			position.Position = coord.Coordinate;
			Ecs.AddComponent(entity, position);

			ResourceSourceComponent resource = new ResourceSourceComponent();
			List<ResourceSlot> slots = new List<ResourceSlot>(4);
			TryAddSlotResources(x, y, graph, slots);
			resource.Slots = slots.ToArray();
			Ecs.AddComponent(entity, resource);

			ResourceAmountComponent amount = new ResourceAmountComponent();
			amount.Infinite = false;
			amount.CurrentAmount = 30;
			Ecs.AddComponent(entity, amount);

			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = EntityType.GoldMine;
			Ecs.AddComponent(entity, typeComponent);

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

		private void TryAddSlotResources(int x, int y, GridGraphComponent graph, List<ResourceSlot> slots)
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

				ResourceSlot slot = new ResourceSlot();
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

		private void TryAddFishSlots(uint lagoonNode, List<ResourceSlot> slots)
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

				ResourceSlot slot = new ResourceSlot();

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
					request.TargetEntityType = EntityType.Tree;
					break;
				case JobType.MineGold:
					request.TargetEntityType = EntityType.GoldMine;
					break;
				case JobType.Fish:
					request.TargetEntityType = EntityType.Fish;
					break;
				case JobType.Flee:
					break;
			}


			Ecs.GetComponent<FSMComponent>(entity).transitionTransitionsFlag = TransitionsFlags.ToSearch;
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