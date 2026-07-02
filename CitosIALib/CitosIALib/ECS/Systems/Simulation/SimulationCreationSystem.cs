using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.Factories;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class SimulationCreationSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, SimulationComponent> simulationComponents;
		private readonly Random random = new Random();

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			simulationComponents = EcsManager.GetComponents<SimulationComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, SimulationComponent> pair in simulationComponents)
			{
				SimulationComponent simulation = pair.Value;

				switch (simulation.State)
				{
					case SimulationState.Load:
						StartSimulation(simulation);
						break;

					case SimulationState.End:
						EndSimulation(simulation);
						break;

					case SimulationState.Delete:
						DeleteSimulation(simulation);
						break;
				}
			}
		}

		public override void PostExecute(float deltaTime)
		{
			simulationComponents = null;
		}

		public override void Dispose() { }

		private void StartSimulation(SimulationComponent simulation)
		{
			Log.LogMessage("Simulation started");
			CreateWorldEntities(simulation.GraphEntity);
			CreateAnimals(simulation.GraphEntity, simulation);

			SetSimulationSystems(true);

			simulation.CurrentTime = 0f;
			simulation.State = SimulationState.Update;
		}

		private void EndSimulation(SimulationComponent simulation)
		{
			Log.LogMessage("Simulation ended");
			simulation.State = SimulationState.Evolve;
			SetSimulationSystems(false);
		}

		private void DeleteSimulation(SimulationComponent simulation)
		{
			EcsManager.DestroyNonPersistentEntities();
			simulation.State = SimulationState.Load;
			Log.LogMessage("Simulation deleted");
		}

		private SpeciesGenerationData LoadGeneration(EntityType species, int generation)
		{
			SaveSystem saveSystem = ServiceProvider.Instance.GetService<SaveSystem>();

			if (saveSystem.HasGeneration(species, generation))
			{
				return saveSystem.LoadGeneration(species, generation);
			}

			SpeciesGenerationData data = CreateGeneration(species, generation);
			saveSystem.SaveGeneration(data);

			return data;
		}

		private void CreateWorldEntities(uint graphEntity)
		{
			int centerX = 100;
			int centerY = 100;

			BuildingFactory.CreateAlarm(EcsManager, 3);

			uint townCenterId = BuildingFactory.CreateTownCenter(EcsManager, graphEntity, centerX, centerY);

			EntityFactory.CreateVillager(EcsManager, graphEntity, centerX + 1, centerY, townCenterId);
			EntityFactory.CreateVillager(EcsManager, graphEntity, centerX + 1, centerY - 1, townCenterId);
			EntityFactory.CreateVillager(EcsManager, graphEntity, centerX + 1, centerY + 1, townCenterId);
			EntityFactory.CreateVillager(EcsManager, graphEntity, centerX - 1, centerY, townCenterId);
			EntityFactory.CreateVillager(EcsManager, graphEntity, centerX - 1, centerY - 1, townCenterId);
			EntityFactory.CreateVillager(EcsManager, graphEntity, centerX - 1, centerY + 1, townCenterId);
			EntityFactory.CreateVillager(EcsManager, graphEntity, centerX, centerY + 1, townCenterId);
			EntityFactory.CreateVillager(EcsManager, graphEntity, centerX, centerY - 1, townCenterId);

			EntityFactory.CreateCaravan(EcsManager, graphEntity, centerX, centerY - 2, townCenterId);
			EntityFactory.CreateBuilder(EcsManager, graphEntity, centerX, centerY + 2, townCenterId);

			ResourceUtility.CreateForest(EcsManager, graphEntity);
			ResourceUtility.CreateGoldMines(EcsManager, graphEntity);
			ResourceUtility.CreateFish(EcsManager, graphEntity);
		}

		private void CreateAnimals(uint graphEntity, SimulationComponent simulation)
		{
			SpeciesGenerationData rabbitGeneration = LoadGeneration(EntityType.Rabbit, simulation.Generation);
			SpeciesGenerationData lionGeneration = LoadGeneration(EntityType.Lion, simulation.Generation);
			
			//CreateSpecies(graphEntity, rabbitGeneration);
			//CreateSpecies(graphEntity, lionGeneration);
		}

		private void CreateSpecies(uint graphEntity, SpeciesGenerationData generation)
		{
			foreach (SavedAnimal t in generation.Animals)
			{
				NodeCoordinateComponent<CoordinateType> position = GetRandomSpawnPosition(graphEntity);

				switch (generation.Species)
				{
					case EntityType.Rabbit:
						AnimalFactory.CreateRabbit(EcsManager, generation, t, position);
						break;

					case EntityType.Lion:
						AnimalFactory.CreateLion(EcsManager, generation, t, position);
						break;
				}
			}

			return;

			NodeCoordinateComponent<CoordinateType> GetRandomSpawnPosition(uint graphEntity)
			{
				GridGraphComponent graph = EcsManager.GetComponent<GridGraphComponent>(graphEntity);

				while (true)
				{
					int x = random.Next(0, graph.Width);
					int y = random.Next(0, graph.Height);

					if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
					{
						continue;
					}

					NodeTypeComponent nodeType = EcsManager.GetComponent<NodeTypeComponent>(node);

					if (TraversalRulesUtility.IsBlocked(TraversalType.Rabbit, nodeType.NodeType))
					{
						continue;
					}

					if (ResourceUtility.HasBlockingEntityAtPosition(EcsManager, x, y))
					{
						continue;
					}

					return EcsManager.GetComponent<NodeCoordinateComponent<CoordinateType>>(node);
				}
			}
		}

		private SpeciesGenerationData CreateGeneration(EntityType species, int generation)
		{
			SpeciesGenerationData generationData = new SpeciesGenerationData();

			generationData.Species = species;
			generationData.Generation = generation;
			generationData.AverageFitness = 0;
			generationData.MutationRate = 0.03f;
			generationData.MutationStrength = 0.2f;

			generationData.BrainArchitectures = CreateArchitectures(species);

			int population = 0;

			switch (species)
			{
				case EntityType.Rabbit:
					population = EvolutionSettings.TotalRabbitPopulation;
					break;

				case EntityType.Lion:
					population = EvolutionSettings.TotalLionPopulation;
					break;
			}

			generationData.Animals = new SavedAnimal[population];

			for (int i = 0; i < population; i++)
			{
				generationData.Animals[i] = CreateRandomAnimal(generationData.BrainArchitectures);
			}

			return generationData;

			int[][] CreateArchitectures(EntityType species)
			{
				int[][] architectures = new int[Enum.GetValues(typeof(BrainType)).Length][];

				switch (species)
				{
					case EntityType.Rabbit:
						architectures[(int)BrainType.FSM] = new[] { 2, 3, 1 };
						architectures[(int)BrainType.Escape] = new[] { 3, 4, 3 };
						break;

					case EntityType.Lion:
						architectures[(int)BrainType.FSM] = new[] { 2, 3, 1 };
						break;
				}

				return architectures;
			}
		}

		private SavedAnimal CreateRandomAnimal(int[][] architectures)
		{
			SavedAnimal animal = new SavedAnimal();

			animal.Brains = new float[architectures.Length][];

			for (int i = 0; i < architectures.Length; i++)
			{
				if (architectures[i] == null)
				{
					continue;
				}

				int genes = CalculateGenomeSize(architectures[i]);

				animal.Brains[i] = new float[genes];

				for (int j = 0; j < genes; j++)
				{
					animal.Brains[i][j] = (float)(random.NextDouble() * 2.0 - 1.0);
				}
			}

			return animal;

			int CalculateGenomeSize(int[] architecture)
			{
				int total = 0;

				for (int i = 0; i < architecture.Length - 1; i++)
				{
					total += architecture[i] * architecture[i + 1];
					total += architecture[i + 1];
				}

				return total;
			}
		}

		private void SetSimulationSystems(bool status)
		{
			EcsManager.SetSystem<FSMSystem>(status);
			EcsManager.SetSystem<ResourceSystem>(status);
			EcsManager.SetSystem<TransferResourcesSystem>(status);

			EcsManager.SetSystem<VillagerDecisionSystem>(status);
			EcsManager.SetSystem<ResourceGatherSystem>(status);
			EcsManager.SetSystem<ResourceReservationSystem<CoordinateType>>(status);

			EcsManager.SetSystem<CaravanDecisionSystem>(status);
			EcsManager.SetSystem<DeliverySystem>(status);

			EcsManager.SetSystem<BuilderDecisionSystem>(status);
			EcsManager.SetSystem<ConstructionReservationSystem<CoordinateType>>(status);
			EcsManager.SetSystem<ConstructionBuildSystem>(status);
			EcsManager.SetSystem<BuildingSystem>(status);

			EcsManager.SetSystem<AlarmSystem>(status);

			EcsManager.SetSystem<VoronoiBuildSystem<CoordinateType>>(status);
			EcsManager.SetSystem<VoronoiTargetSystem<CoordinateType>>(status);
			EcsManager.SetSystem<PathfindingSystem<CoordinateType>>(status);
			EcsManager.SetSystem<MovementSystem<CoordinateType>>(status);
			EcsManager.SetSystem<FlockingSystem<CoordinateType>>(status);

			EcsManager.SetSystem<BrainExecutionSystem>(status);
			EcsManager.SetSystem<WorldSenseSystem>(status);

			EcsManager.SetSystem<LionDecisionSystem>(status);
			EcsManager.SetSystem<LionInputSystem>(status);

			EcsManager.SetSystem<RabbitDecisionSystem>(status);
			EcsManager.SetSystem<RabbitInputSystem>(status);
			EcsManager.SetSystem<RabbitEatSystem>(status);
			EcsManager.SetSystem<RabbitEscapeSystem>(status);
			EcsManager.SetSystem<RabbitEscapeRewardSystem>(status);
		}
	}
}