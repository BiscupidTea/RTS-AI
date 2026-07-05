using System.Collections.Generic;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.Factories
{
	public static class ResourceFactory
	{
		public static uint CreateTree(ECSManager ecs, uint graphEntity, int x, int y, int resourceAmount)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.EntityType(EntityType.Tree));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			List<ReservationSlot> slots =
				ResourceUtility.CreateResourceSlots(ecs, graph, x, y);

			ecs.AddComponent(entity, EcsEntityComponent.Seed(VoronoiGroup.Wood, true));
			ecs.AddComponent(entity, EcsEntityComponent.ResourceSource(EcsEntityComponent.Slots(slots)));
			ecs.AddComponent(entity, EcsEntityComponent.ResourceAmount(false, resourceAmount));

			return entity;
		}

		public static uint CreateDeadTree(ECSManager ecs, uint graphEntity, int x, int y)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.EntityType(EntityType.DeadTree));
			ecs.AddComponent(entity, EcsEntityComponent.Seed(VoronoiGroup.DeadTree, true));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			return entity;
		}

		public static uint CreateGoldMine(ECSManager ecs, uint graphEntity, int x, int y, int resourceAmount)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.EntityType(EntityType.GoldMine));

			if (!TryAddPosition(ecs, graphEntity, entity, x, y))
			{
				return entity;
			}

			GridGraphComponent graph = ecs.GetComponent<GridGraphComponent>(graphEntity);

			List<ReservationSlot> slots =
				ResourceUtility.CreateResourceSlots(ecs, graph, x, y);

			ecs.AddComponent(entity, EcsEntityComponent.Seed(VoronoiGroup.Gold, true));
			ecs.AddComponent(entity, EcsEntityComponent.ResourceSource(EcsEntityComponent.Slots(slots)));
			ecs.AddComponent(entity, EcsEntityComponent.ResourceAmount(false, resourceAmount));

			return entity;
		}

		public static uint CreateFish(ECSManager ecs, uint graphEntity, uint lagoonNode)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.EntityType(EntityType.Fish));

			NodeCoordinateComponent<CoordinateType> coord =
				ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(lagoonNode);

			ecs.AddComponent(entity, EcsEntityComponent.Position(coord));
			ecs.AddComponent(entity, EcsEntityComponent.CreateDependency(lagoonNode, true));

			List<ReservationSlot> slots =
				ResourceUtility.CreateFishSlots(ecs, graphEntity, lagoonNode);

			ecs.AddComponent(entity, EcsEntityComponent.Seed(VoronoiGroup.Food, true));
			ecs.AddComponent(entity, EcsEntityComponent.ResourceSource(EcsEntityComponent.Slots(slots)));

			ecs.AddComponent(entity, EcsEntityComponent.ResourceAmount(true, 1000));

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
			ecs.AddComponent(entity, EcsEntityComponent.Position(nodeCoordinate));

			return true;
		}
	}
}