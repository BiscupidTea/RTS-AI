using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.ECS.Systems;
using CitosIALib.Events;
using CitosIALib.Factories;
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

		public Simulation()
		{
			ServiceProvider.Instance.AddService<EventBus>(new EventBus());
			ServiceProvider.Instance.AddService<ECSManager>(new ECSManager(4));

			eventBus.Subscribe<EntityDestroyedEvent>(OnEntityDestroyed);

			Ecs.RegisterSystem(new SimulationUpdateSystem(), true);
			Ecs.RegisterSystem(new SimulationCreationSystem(), true);
			Ecs.RegisterSystem(new SimulationLoadSystem(), true);
			Ecs.RegisterSystem(new EvolutionSystem(), false);
			Ecs.RegisterSystem(new DependencySystem(), true);
			Ecs.RegisterSystem(new DestroySystem(), true);

			InitEcs();
		}

		public void Init( /*saveDataGenes or = null*/)
		{
			CreateWorld();

			uint simulationEntity = Ecs.CreateEntity();
			SimulationComponent simulationComponent = new SimulationComponent();
			if (true /*saveDataGenes == null*/)
			{
				simulationComponent.State = SimulationState.NoLoadGenes;
				simulationComponent.Generation = 0;
			}
			else
			{
				//simulationComponent.State = SimulationState.LoadGenes;
				//simulationComponent.Generation = x;
			}
			
			simulationComponent.CurrentTime = 0;
			simulationComponent.SimulationDuration = 180.0f;
			simulationComponent.GraphEntity = graphEntity;
			Ecs.AddComponent(simulationEntity, simulationComponent);
			
			EvolutionComponent evolutionComponent = new EvolutionComponent();
			evolutionComponent.EliteCount = 5;
			evolutionComponent.RabbitPopulation = 40;
			evolutionComponent.LionPopulation = 15;
			evolutionComponent.RollbackPercentage = 0.15f;
			evolutionComponent.StagnationPercentage = 0.5f;
			Ecs.AddComponent(simulationEntity,  evolutionComponent);
		}

		public void Dispose()
		{
			eventBus.Unsubscribe<EntityDestroyedEvent>(OnEntityDestroyed);

			ServiceProvider.Instance.RemoveService<ECSManager>();
			ServiceProvider.Instance.RemoveService<EventBus>();
		}

		#region Creation

		private void CreateWorld()
		{
			Log.LogMessage("Create Graph");
			graphEntity = MapFactory.CreateGraph(Ecs, 200, 200, 1f);
			MapFactory.BuildNeighbours(Ecs, graphEntity);

			Log.LogMessage("Create Terrain");
			MapFactory.CreateDefaultTerrain(Ecs, graphEntity);

			Log.LogMessage("Create Voronoi Maps");
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Villager, VoronoiGroup.Wood);
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Villager, VoronoiGroup.Gold);
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Villager, VoronoiGroup.Food);

			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Builder, VoronoiGroup.Construction);

			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Villager, VoronoiGroup.Shelter);
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Builder, VoronoiGroup.Shelter);
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Caravan, VoronoiGroup.Shelter);
		}

		#endregion

		#region Actions

		private void OnEntityDestroyed(in EntityDestroyedEvent data)
		{
			switch (data.EntityType)
			{
				case EntityType.ConstructionSite:
					BuildingFactory.CreateTower(Ecs, graphEntity, (int)data.Position.X, (int)data.Position.Y);
					break;

				case EntityType.Tree:
					ResourceFactory.CreateDeadTree(Ecs, graphEntity, (int)data.Position.X, (int)data.Position.Y);
					break;
			}
		}

		public bool TryCreateConstructionSite(int x, int y)
		{
			if (ResourceUtility.HasBlockingEntityAtPosition(Ecs, x, y))
			{
				return false;
			}

			BuildingFactory.CreateConstructionSite(Ecs, graphEntity, x, y);
			return true;
		}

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
					EntityFactory.CreateVillager(Ecs, graphEntity, spawnPositionX, spawnPositionY, townCenterId);
					break;

				case EntityType.Builder:
					EntityFactory.CreateBuilder(Ecs, graphEntity, spawnPositionX, spawnPositionY, townCenterId);
					break;

				case EntityType.Caravan:
					EntityFactory.CreateCaravan(Ecs, graphEntity, spawnPositionX, spawnPositionY, townCenterId);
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

					if (ResourceUtility.HasBlockingEntityAtPosition(Ecs, x, y))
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

		#endregion

		public void Update(float deltaTime)
		{
			Ecs.Tick(deltaTime);
		}

		private void InitEcs()
		{
			Log.LogMessage("Register ECS Systems");
			Ecs.RegisterSystem(new FSMSystem(), false);

			Ecs.RegisterSystem(new ResourceSystem(), false);
			Ecs.RegisterSystem(new TransferResourcesSystem(), false);

			Ecs.RegisterSystem(new VillagerDecisionSystem(), false);
			Ecs.RegisterSystem(new ResourceGatherSystem(), false);
			Ecs.RegisterSystem(new ResourceReservationSystem<CoordinateType>(), false);

			Ecs.RegisterSystem(new CaravanDecisionSystem(), false);
			Ecs.RegisterSystem(new DeliverySystem(), false);

			Ecs.RegisterSystem(new BuilderDecisionSystem(), false);
			Ecs.RegisterSystem(new ConstructionReservationSystem<CoordinateType>(), false);
			Ecs.RegisterSystem(new ConstructionBuildSystem(), false);
			Ecs.RegisterSystem(new BuildingSystem(), false);

			Ecs.RegisterSystem(new AlarmSystem(), false);

			Ecs.RegisterSystem(new VoronoiBuildSystem<CoordinateType>(), false);
			Ecs.RegisterSystem(new VoronoiTargetSystem<CoordinateType>(), false);

			Ecs.RegisterSystem(new PathfindingSystem<CoordinateType>(), false);
			Ecs.RegisterSystem(new MovementSystem<CoordinateType>(), false);
			Ecs.RegisterSystem(new FlockingSystem<CoordinateType>(), false);

			Ecs.RegisterSystem(new BrainExecutionSystem(), false);

			Ecs.RegisterSystem(new LionDecisionSystem(), false);
			Ecs.RegisterSystem(new LionInputSystem(), false);
			Ecs.RegisterSystem(new LionHuntSystem(), false);

			Ecs.RegisterSystem(new RabbitDecisionSystem(), false);
			Ecs.RegisterSystem(new RabbitInputSystem(), false);
			Ecs.RegisterSystem(new RabbitEscapeRewardSystem(), false);
			Ecs.RegisterSystem(new RabbitEatSystem(), false);
			Ecs.RegisterSystem(new RabbitEscapeSystem(), false);

			Ecs.Init();
		}
	}
}