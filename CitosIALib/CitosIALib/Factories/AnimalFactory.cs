using CitosIALib.Agents;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.Factories
{
	public static class AnimalFactory
	{
		public static uint CreateRabbit(ECSManager ecs, uint graphEntity, SavedAnimal data, int generation)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Rabbit));
			ecs.AddComponent(entity, EcsGeneticComponent.CreateGenerationComponent(generation));

			AddCommonAnimalComponents(ecs, entity, graphEntity);
			ecs.AddComponent(entity, EcsEntityComponent.CreateVoronoiRequest(TraversalType.Rabbit, VoronoiGroup.DeadTree));

			GeneticFactory.AttachRabbitBrains(ecs, entity, data);

			return entity;
		}

		public static uint CreateLion(ECSManager ecs, uint graphEntity, SavedAnimal data, int generation)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.CreateEntityType(EntityType.Lion));
			ecs.AddComponent(entity, EcsGeneticComponent.CreateGenerationComponent(generation));

			AddCommonAnimalComponents(ecs, entity, graphEntity);

			GeneticFactory.AttachLionBrains(ecs, entity, data);

			return entity;
		}

		private static void AddCommonAnimalComponents(ECSManager ecs, uint entity, uint graphEntity)
		{
			ecs.AddComponent(entity, EcsEntityComponent.CreateFSM(Behaviours.Idle));
			ecs.AddComponent(entity, EcsEntityComponent.CreatePathfinding(TraversalType.Rabbit));

			ecs
		}
	}
}