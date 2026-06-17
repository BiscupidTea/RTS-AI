using System.Collections.Generic;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.Factories
{
	public static class BuildingFactory
	{
		public static uint CreateTownCenter(ECSManager ecs, uint graphEntity, int x, int y)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.TownCenter));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			ecs.AddComponent(entity, EcsEntityComponent.CreateInventory(200, 200, 200, int.MaxValue, int.MaxValue, int.MaxValue));
			ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Shelter, true));

			return entity;
		}

		public static uint CreateTower(ECSManager ecs, uint graphEntity, int x, int y)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Tower));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Shelter, true));

			return entity;
		}

		public static uint CreateConstructionSite(ECSManager ecs, uint graphEntity, int x, int y)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.ConstructionSite));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Construction, true));

			List<ReservationSlot> slots = ResourceUtility.CreateResourceSlots(ecs, graph, x, y);

			ecs.AddComponent(entity, EcsEntityComponent.CreateConstructionSite(EcsEntityComponent.CreateSlots(slots)));
			ecs.AddComponent(entity, EcsEntityComponent.CreateConstructionProgress(75, 40));

			return entity;
		}

		public static uint CreateAlarm(ECSManager ecs, float shelteredTime)
		{
			uint entity = ecs.CreateEntity();

			AlarmComponent component = new AlarmComponent();

			component.Active = false;
			component.ShelteredTime = shelteredTime;
			component.CurrentShelteredTimer = 0f;
			component.TotalUnits = 0;
			component.ShelteredUnits = 0;
			component.UnitsCollected = false;

			ecs.AddComponent(entity, component);

			return entity;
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