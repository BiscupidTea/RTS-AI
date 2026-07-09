using CitosIALib.ECS;
using CitosIALib.ECS.Systems;
using CitosIALib.Map;

namespace CitosIALib.Tools
{
	public static class SystemsUtility
	{
		public static void Register(ECSManager Ecs)
		{
			Log.LogMessage("Register ECS Systems");
			Ecs.RegisterSystem(new FSMSystem(), false);

			Ecs.RegisterSystem(new ResourceSystem(), false);
			Ecs.RegisterSystem(new TransferResourcesSystem(), false);
			Ecs.RegisterSystem(new CivilizationDecisionSystem(), false);
			
			Ecs.RegisterSystem(new VillagerDecisionSystem(), false);
			Ecs.RegisterSystem(new ResourceGatherSystem(), false);
			Ecs.RegisterSystem(new ResourceReservationSystem<CoordinateType>(), false);

			Ecs.RegisterSystem(new DeliverySystem(), false);
			Ecs.RegisterSystem(new CaravanDecisionSystem(), false);
			
			Ecs.RegisterSystem(new BuilderDecisionSystem(), false);
			Ecs.RegisterSystem(new ConstructionBuildSystem(), false);
			Ecs.RegisterSystem(new BuildingSystem(), false);
			Ecs.RegisterSystem(new ConstructionReservationSystem<CoordinateType>(), false);
			Ecs.RegisterSystem(new ConstructionAvailabilitySystem(), false);

			Ecs.RegisterSystem(new AlarmRequestSystem(), false);
			Ecs.RegisterSystem(new AlarmSystem(), false);
			Ecs.RegisterSystem(new ShelterSystem(), false);

			Ecs.RegisterSystem(new VoronoiBuildSystem<CoordinateType>(), false);
			Ecs.RegisterSystem(new VoronoiTargetSystem<CoordinateType>(), false);

			Ecs.RegisterSystem(new PathfindingSystem<CoordinateType>(), false);
			Ecs.RegisterSystem(new MovementSystem<CoordinateType>(), false);
			Ecs.RegisterSystem(new FlockingSystem<CoordinateType>(), false);

			Ecs.RegisterSystem(new BrainExecutionSystem(), false);

			Ecs.RegisterSystem(new LionDecisionSystem(), false);
			Ecs.RegisterSystem(new LionInputSystem(), false);
			Ecs.RegisterSystem(new LionHuntSystem(), false);
			Ecs.RegisterSystem(new LionSenseSystem(), false);

			Ecs.RegisterSystem(new RabbitDecisionSystem(), false);
			Ecs.RegisterSystem(new RabbitInputSystem(), false);
			Ecs.RegisterSystem(new RabbitEscapeRewardSystem(), false);
			Ecs.RegisterSystem(new RabbitEatSystem(), false);
			Ecs.RegisterSystem(new RabbitEscapeSystem(), false);
			Ecs.RegisterSystem(new RabbitSenseSystem(), false);

			Ecs.Init();
		}

		public static void SetState(ECSManager Ecs, bool state)
		{
			Ecs.SetSystem<FSMSystem>(state);

			Ecs.SetSystem<ResourceSystem>(state);
			Ecs.SetSystem<TransferResourcesSystem>(state);
			Ecs.SetSystem<CivilizationDecisionSystem>(state);
			
			Ecs.SetSystem<VillagerDecisionSystem>(state);
			Ecs.SetSystem<ResourceGatherSystem>(state);
			Ecs.SetSystem<ResourceReservationSystem<CoordinateType>>(state);
			Ecs.SetSystem<ConstructionAvailabilitySystem>(state);
			
			Ecs.SetSystem<DeliverySystem>(state);
			Ecs.SetSystem<CaravanDecisionSystem>(state);
			
			Ecs.SetSystem<BuilderDecisionSystem>(state);
			Ecs.SetSystem<ConstructionBuildSystem>(state);
			Ecs.SetSystem<BuildingSystem>(state);
			Ecs.SetSystem<ConstructionReservationSystem<CoordinateType>>(state);

			Ecs.SetSystem<AlarmRequestSystem>(state);
			Ecs.SetSystem<AlarmSystem>(state);
			Ecs.SetSystem<ShelterSystem>(state);

			Ecs.SetSystem<VoronoiBuildSystem<CoordinateType>>(state);
			Ecs.SetSystem<VoronoiTargetSystem<CoordinateType>>(state);

			Ecs.SetSystem<PathfindingSystem<CoordinateType>>(state);
			Ecs.SetSystem<MovementSystem<CoordinateType>>(state);
			Ecs.SetSystem<FlockingSystem<CoordinateType>>(state);

			Ecs.SetSystem<BrainExecutionSystem>(state);

			Ecs.SetSystem<LionDecisionSystem>(state);
			Ecs.SetSystem<LionInputSystem>(state);
			Ecs.SetSystem<LionHuntSystem>(state);
			//Ecs.SetSystem<LionSenseSystem>(state);

			Ecs.SetSystem<RabbitDecisionSystem>(state);
			Ecs.SetSystem<RabbitInputSystem>(state);
			Ecs.SetSystem<RabbitEscapeRewardSystem>(state);
			Ecs.SetSystem<RabbitEatSystem>(state);
			Ecs.SetSystem<RabbitEscapeSystem>(state);
			//Ecs.SetSystem<RabbitSenseSystem>(state);
		}
	}
}