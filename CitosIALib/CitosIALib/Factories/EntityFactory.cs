using CitosIALib.Agents;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Save;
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

		public static uint CreateVillager(ECSManager ecs, uint graphEntity, int x, int y, uint townCenter, JobType jobType, VoronoiGroup group)
		{
			uint entity = ecs.CreateEntity();
			ecs.AddComponent(entity, EcsEntityComponent.EntityType(EntityType.Villager));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			AddHumanoidMovement(ecs, entity, EntitySettings.VillagerSpeedMovement);

			ecs.AddComponent(entity, EcsEntityComponent.Fsm(Behaviours.Idle));

			ecs.AddComponent(entity, EcsEntityComponent.Pathfinding(TraversalType.Villager));
			ecs.AddComponent(entity, EcsEntityComponent.VoronoiRequest(TraversalType.Villager, group));

			ecs.AddComponent(entity, EcsEntityComponent.Job(townCenter, jobType));
			ecs.AddComponent(entity, EcsEntityComponent.Shelter());

			ecs.AddComponent(entity, EcsEntityComponent.Transfer(entity, townCenter));
			ecs.AddComponent(entity, EcsEntityComponent.Inventory(0, 0, 15, 15, 15, 15));

			ecs.AddComponent(entity, EcsEntityComponent.Gather());

			TownCenterComponent townCenterOwner = ecs.GetComponent<TownCenterComponent>(townCenter);
			townCenterOwner.CreatedVillagers++;

			return entity;
		}

		public static uint CreateCaravan(ECSManager ecs, uint graphEntity, int x, int y, uint townCenter)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.EntityType(EntityType.Caravan));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			AddHumanoidMovement(ecs, entity, EntitySettings.CaravanSpeedMovement);

			ecs.AddComponent(entity, EcsEntityComponent.Fsm(Behaviours.Idle));

			ecs.AddComponent(entity, EcsEntityComponent.Pathfinding(TraversalType.Caravan));
			ecs.AddComponent(entity, EcsEntityComponent.VoronoiRequest(TraversalType.Caravan, VoronoiGroup.None));

			ecs.AddComponent(entity, EcsEntityComponent.Job(townCenter, JobType.DeliverResources));
			ecs.AddComponent(entity, EcsEntityComponent.Shelter());

			ecs.AddComponent(entity, EcsEntityComponent.Transfer(entity, townCenter));
			ecs.AddComponent(entity, EcsEntityComponent.Inventory(0, 0, 0, 30, 30, 30));

			ecs.AddComponent(entity, EcsEntityComponent.Caravan());

			TownCenterComponent townCenterOwner = ecs.GetComponent<TownCenterComponent>(townCenter);
			townCenterOwner.CreatedCaravans++;

			return entity;
		}

		public static uint CreateBuilder(ECSManager ecs, uint graphEntity, int x, int y, uint townCenter)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.EntityType(EntityType.Builder));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			AddHumanoidMovement(ecs, entity, EntitySettings.BuilderSpeedMovement);

			ecs.AddComponent(entity, EcsEntityComponent.Fsm(Behaviours.Idle));

			ecs.AddComponent(entity, EcsEntityComponent.Pathfinding(TraversalType.Builder));
			ecs.AddComponent(entity, EcsEntityComponent.VoronoiRequest(TraversalType.Builder, VoronoiGroup.Construction));

			ecs.AddComponent(entity, EcsEntityComponent.Job(townCenter, JobType.Build));
			ecs.AddComponent(entity, EcsEntityComponent.Shelter());

			ecs.AddComponent(entity, EcsEntityComponent.Transfer(entity, townCenter));
			ecs.AddComponent(entity, EcsEntityComponent.Inventory(20, 20, 20, 20, 20, 20));

			ecs.AddComponent(entity, EcsEntityComponent.Builder(EntitySettings.BuilderBuildingTime));

			TownCenterComponent townCenterOwner = ecs.GetComponent<TownCenterComponent>(townCenter);
			townCenterOwner.CreatedBuilders++;

			return entity;
		}

		private static void AddHumanoidMovement(ECSManager ecs, uint entity, float speed)
		{
			ecs.AddComponent(entity, EcsEntityComponent.Movement(speed));
			ecs.AddComponent(entity,
				EcsEntityComponent.Flocking(NeighborRadius, MaxOffset, SeparationWeight, CohesionWeight, AlignmentWeight, DirectionWeight));
		}

		private static bool TryAddPosition(ECSManager ecs, uint graphEntity, uint entity, int x, int y)
		{
			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			if (!GraphUtility.TryGetNode(graph, x, y, out uint nodeEntity))
			{
				return false;
			}

			NodeCoordinateComponent<CoordinateType> nodeCoordinate = ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);
			ecs.AddComponent(entity, EcsEntityComponent.Position(nodeCoordinate));

			return true;
		}
	}
}