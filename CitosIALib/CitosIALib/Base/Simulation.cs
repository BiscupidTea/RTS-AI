using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.ECS.Systems;
using CitosIALib.Events;
using CitosIALib.Factories;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.Base
{
	[Serializable]
	public class Simulation : IDisposable
	{
		public ECSManager Ecs => ServiceProvider.Instance.GetService<ECSManager>();
		private EventBus eventBus => ServiceProvider.Instance.GetService<EventBus>();
		private uint graphEntity;
		private uint simulationEntity;

		public Simulation(string savePath, int seed = 12345)
		{
			ServiceProvider.Instance.AddService<EventBus>(new EventBus());
			
			int threads = Math.Max(1, Environment.ProcessorCount - 2);
			ECSDiagnostics diagnostics = new ECSDiagnostics();
			ServiceProvider.Instance.AddService<ECSManager>(new ECSManager(32, diagnostics));
			//ServiceProvider.Instance.AddService<ECSManager>(new ECSManager(threads));
			
			ServiceProvider.Instance.AddService<SaveSystem>(new SaveSystem(savePath));
			ServiceProvider.Instance.AddService<RandomService>(new RandomService(seed));

			eventBus.Subscribe<EntityDestroyedEvent>(OnEntityDestroyed);

			Ecs.RegisterSystem(new SimulationUpdateSystem(), true);
			Ecs.RegisterSystem(new SimulationCreationSystem(), true);
			Ecs.RegisterSystem(new EvolutionSystem(), true);
			Ecs.RegisterSystem(new DependencySystem(), true);
			Ecs.RegisterSystem(new DestroySystem(), true);

			SystemsUtility.Register(Ecs);
		}

		public void Init(SimulationSettingsComponent settings)
		{
			CreateWorld(settings);

			simulationEntity = Ecs.CreateEntity();

			SimulationComponent simulationComponent = new SimulationComponent();
			simulationComponent.RabbitGeneration = settings.RabbitGeneration;
			simulationComponent.LionGeneration = settings.LionGeneration;
			simulationComponent.State = SimulationState.Load;
			simulationComponent.CurrentTime = 0;
			simulationComponent.SimulationDuration = 180.0f;
			simulationComponent.GraphEntity = graphEntity;

			Ecs.AddComponent(simulationEntity, simulationComponent);
			Ecs.AddComponent(simulationEntity, settings);
			Ecs.AddComponent(simulationEntity, new PersistentComponent());
		}

		public void Dispose()
		{
			eventBus.Unsubscribe<EntityDestroyedEvent>(OnEntityDestroyed);

			ServiceProvider.Instance.RemoveService<ECSManager>();
			ServiceProvider.Instance.RemoveService<EventBus>();
			ServiceProvider.Instance.RemoveService<RandomService>();
			ServiceProvider.Instance.RemoveService<SaveSystem>();
		}

		#region Creation

		private void CreateWorld(SimulationSettingsComponent settings)
		{
			//Log.LogMessage("Create Graph");
			graphEntity = MapFactory.CreateGraph(Ecs, settings.MapWidth, settings.MapHeight, settings.NodeGap);

			MapFactory.BuildNeighbours(Ecs, graphEntity);

			//Log.LogMessage("Create Terrain");
			MapFactory.CreateTerrain(Ecs, graphEntity);

			//Log.LogMessage("Create Voronoi Maps");
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Villager, VoronoiGroup.Wood);
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Villager, VoronoiGroup.Gold);
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Villager, VoronoiGroup.Food);
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Rabbit, VoronoiGroup.DeadTree);

			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Builder, VoronoiGroup.Construction);

			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Villager, VoronoiGroup.Shelter);
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Builder, VoronoiGroup.Shelter);
			MapFactory.CreateVoronoiMap(Ecs, TraversalType.Caravan, VoronoiGroup.Shelter);
		}

		#endregion

		#region Actions

		private void OnEntityDestroyed(in EntityDestroyedEvent data)
		{
			if (!Ecs.TryGetComponent(simulationEntity, out SimulationComponent simulationComponent)) return;
			
			if (simulationComponent.State != SimulationState.Update) return;
				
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

		public void TriggerAlarm()
		{
			ConcurrentDictionary<uint, AlarmComponent> alarms = Ecs.GetComponents<AlarmComponent>();

			foreach (KeyValuePair<uint, AlarmComponent> pair in alarms)
			{
				if (Ecs.HasComponent<AlarmTriggerComponent>(pair.Key))
				{
					continue;
				}

				Ecs.AddComponent(pair.Key, new AlarmTriggerComponent());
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
	}
}