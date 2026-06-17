using System.Collections.Generic;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.Factories
{
	public static class ResourceFactory
	{
		public static uint CreateTree(ECSManager ecs, uint graphEntity, int x, int y)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Tree));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			List<ReservationSlot> slots = ResourceUtility.CreateResourceSlots(ecs, graph, x, y);

			ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Wood, true));
			ecs.AddComponent(entity, EcsEntityComponent.CreateResourceSource(EcsEntityComponent.CreateSlots(slots)));
			ecs.AddComponent(entity, EcsEntityComponent.CreateResourceAmount(false, 30));

			return entity;
		}

		public static uint CreateDeadTree(ECSManager ecs, uint graphEntity, int x, int y)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.DeadTree));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			return entity;
		}

		public static uint CreateGoldMine(ECSManager ecs, uint graphEntity, int x, int y)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.GoldMine));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			List<ReservationSlot> slots = ResourceUtility.CreateResourceSlots(ecs, graph, x, y);

			ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Gold, true));
			ecs.AddComponent(entity, EcsEntityComponent.CreateResourceSource(EcsEntityComponent.CreateSlots(slots)));
			ecs.AddComponent(entity, EcsEntityComponent.CreateResourceAmount(false, 30));

			return entity;
		}

		public static uint CreateFish(ECSManager ecs, uint graphEntity, uint lagoonNode)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Fish));

			NodeCoordinateComponent<CoordinateType> coord = ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(lagoonNode);

			ecs.AddComponent(entity, EcsEntityComponent.CreatePosition(coord));
			ecs.AddComponent(entity, EcsEntityComponent.CreateDependency(lagoonNode, true));

			List<ReservationSlot> slots = ResourceUtility.CreateFishSlots(ecs, graphEntity, lagoonNode);

			ecs.AddComponent(entity, EcsEntityComponent.CreateSeed(VoronoiGroup.Food, true));
			ecs.AddComponent(entity, EcsEntityComponent.CreateResourceSource(EcsEntityComponent.CreateSlots(slots)));
			ecs.AddComponent(entity, EcsEntityComponent.CreateResourceAmount(true, 0));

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