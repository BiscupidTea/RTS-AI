using CitosIALib.Agents;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.Factories
{
	public static class EntityFactory
	{
		private const float NeighborRadius = 1.2f;
		private const float MaxOffset = 0.25f;

		private const float SeparationWeight = 1.0f;
		private const float CohesionWeight = 0.25f;
		private const float AlignmentWeight = 0.25f;
		private const float DirectionWeight = 1.0f;

		public static uint CreateVillager(ECSManager ecs, uint graphEntity, int x, int y, uint townCenter)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Villager));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			AddHumanoidMovement(ecs, entity, 8f);

			ecs.AddComponent(entity, EcsEntityComponent.CreateFSM(Behaviours.Idle));

			ecs.AddComponent(entity, EcsEntityComponent.CreatePathfinding(TraversalType.Villager));
			ecs.AddComponent(entity, EcsEntityComponent.CreateVoronoiRequest(TraversalType.Villager, VoronoiGroup.None));

			ecs.AddComponent(entity, EcsEntityComponent.CreateJob(townCenter, JobType.None));
			ecs.AddComponent(entity, EcsEntityComponent.CreateShelterComponent());

			ecs.AddComponent(entity, EcsEntityComponent.CreateTransfer(entity, townCenter));
			ecs.AddComponent(entity, EcsEntityComponent.CreateInventory(0, 0, 15, 15, 15, 15));

			ecs.AddComponent(entity, EcsEntityComponent.CreateGatherComponent());

			return entity;
		}

		public static uint CreateCaravan(ECSManager ecs, uint graphEntity, int x, int y, uint townCenter)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Caravan));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			AddHumanoidMovement(ecs, entity, 10f);

			ecs.AddComponent(entity, EcsEntityComponent.CreateFSM(Behaviours.Idle));

			ecs.AddComponent(entity, EcsEntityComponent.CreatePathfinding(TraversalType.Caravan));
			ecs.AddComponent(entity, EcsEntityComponent.CreateVoronoiRequest(TraversalType.Villager, VoronoiGroup.None));

			ecs.AddComponent(entity, EcsEntityComponent.CreateJob(townCenter, JobType.DeliverResources));
			ecs.AddComponent(entity, EcsEntityComponent.CreateShelterComponent());

			ecs.AddComponent(entity, EcsEntityComponent.CreateTransfer(entity, townCenter));
			ecs.AddComponent(entity, EcsEntityComponent.CreateInventory(0, 0, 0, 30, 30, 30));

			ecs.AddComponent(entity, EcsEntityComponent.CreateCaravanComponent());

			return entity;
		}

		public static uint CreateBuilder(ECSManager ecs, uint graphEntity, int x, int y, uint townCenter)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Builder));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			AddHumanoidMovement(ecs, entity, 6f);

			ecs.AddComponent(entity, EcsEntityComponent.CreateFSM(Behaviours.Idle));

			ecs.AddComponent(entity, EcsEntityComponent.CreatePathfinding(TraversalType.Builder));
			ecs.AddComponent(entity, EcsEntityComponent.CreateVoronoiRequest(TraversalType.Builder, VoronoiGroup.Construction));

			ecs.AddComponent(entity, EcsEntityComponent.CreateJob(townCenter, JobType.Build));
			ecs.AddComponent(entity, EcsEntityComponent.CreateShelterComponent());

			ecs.AddComponent(entity, EcsEntityComponent.CreateTransfer(entity, townCenter));
			ecs.AddComponent(entity, EcsEntityComponent.CreateInventory(20, 20, 20, 20, 20, 20));

			ecs.AddComponent(entity, EcsEntityComponent.CreateBuilderComponent(0.5f));

			return entity;
		}

		public static uint CreateRabbit(ECSManager ecs, uint graphEntity, int x, int y, uint fsmBrain, uint escapeBrain)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Rabbit));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			ecs.AddComponent(entity, EcsEntityComponent.CreateMovement(12f));

			RabbitBrainComponent brain = new RabbitBrainComponent();
			brain.FSMBrain = fsmBrain;
			brain.EscapeBrain = escapeBrain;

			ecs.AddComponent(entity, brain);

			return entity;
		}

		public static uint CreateLion(ECSManager ecs, uint graphEntity, int x, int y, uint fsmBrain)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Lion));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			ecs.AddComponent(entity, EcsEntityComponent.CreateMovement(10f));

			LionBrainComponent brain = new LionBrainComponent();
			brain.FSMBrain = fsmBrain;

			ecs.AddComponent(entity, brain);

			return entity;
		}

		private static void AddHumanoidMovement(ECSManager ecs, uint entity, float speed)
		{
			ecs.AddComponent(entity, EcsEntityComponent.CreateMovement(speed));

			ecs.AddComponent(entity,
				EcsEntityComponent.CreateFlocking(NeighborRadius, MaxOffset, SeparationWeight, CohesionWeight, AlignmentWeight, DirectionWeight));
		}

		private static bool TryAddPosition(ECSManager ecs, uint graphEntity, uint entity, int x, int y)
		{
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, x, y, out uint nodeEntity))
			{
				return false;
			}

			NodeCoordinateComponent<CoordinateType> nodeCoordinate = ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);
			ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(nodeCoordinate));

			return true;
		}
	}
}