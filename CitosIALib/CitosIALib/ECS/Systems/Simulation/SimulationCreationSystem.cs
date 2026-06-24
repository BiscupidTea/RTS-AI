using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Factories;
using CitosIALib.Map;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class SimulationCreationSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, SimulationComponent> simulationComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			simulationComponents = EcsManager.GetComponents<SimulationComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, SimulationComponent> pair in simulationComponents)
			{
				SimulationComponent simulationComponent = pair.Value;

				if (simulationComponent.State == SimulationState.Start)
				{
					CreateWorldEntities(simulationComponent.GraphEntity);
					CreateAnimals();

					SetEcsStatus(true);

					simulationComponent.CurrentTime = 0f;
					simulationComponent.State = SimulationState.Update;
				}

				if (simulationComponent.State == SimulationState.End)
				{
					SetEcsStatus(false);

					simulationComponent.State = SimulationState.Evolve;
				}

				if (simulationComponent.State == SimulationState.Delete)
				{
					ClearSimulation();

					simulationComponent.State = SimulationState.LoadGenes;
				}
			}
		}

		public override void PostExecute(float deltaTime)
		{
			simulationComponents = null;
		}

		public override void Dispose() { }
		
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
			ResourceUtility.CreateFishInLagoonBorders(EcsManager, graphEntity);
		}
		
		private void CreateAnimals(SpeciesGenerationData rabbitData, SpeciesGenerationData lionData)
		{
			for (int i = 0; i < 40; i++)
			{
				SavedAnimal data = TryGet(rabbitData, i);
				AnimalFactory.CreateRabbit(EcsManager, GraphEntity, data, rabbitData?.Generation ?? 0);
			}

			for (int i = 0; i < 15; i++)
			{
				SavedAnimal data = TryGet(lionData, i);
				AnimalFactory.CreateLion(EcsManager, GraphEntity, data, lionData?.Generation ?? 0);
			}
		}
		
		private void ClearSimulation()
		{
			EcsManager.DestroyNonPersistentEntities();
		}
		
		private void SetEcsStatus(bool status)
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
			
			EcsManager.SetSystem<LionDecisionSystem>(status);
			EcsManager.SetSystem<LionInputSystem>(status);
			EcsManager.SetSystem<LionRewardSystem>(status);
			EcsManager.SetSystem<LionAttackSystem>(status);
			EcsManager.SetSystem<LionHuntSystem>(status);
			
			EcsManager.SetSystem<RabbitDecisionSystem>(status);
			EcsManager.SetSystem<RabbitInputSystem>(status);
			EcsManager.SetSystem<RabbitRewardSystem>(status);
			EcsManager.SetSystem<RabbitEatSystem>(status);
			EcsManager.SetSystem<RabbitEscapeSystem>(status);
		}
	}
}