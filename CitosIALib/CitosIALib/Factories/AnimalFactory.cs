using CitosIALib.Agents;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Pathfinding;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.Factories
{
	public static class AnimalFactory
	{
		public static uint CreateRabbit(ECSManager ecs, SpeciesGenerationData speciesGenerationData, SavedAnimal data,
			NodeCoordinateComponent<CoordinateType> position)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.EntityType(EntityType.Rabbit));
			ecs.AddComponent(entity, EcsEntityComponent.Fsm(Behaviours.Idle));
			ecs.AddComponent(entity, EcsEntityComponent.Pathfinding(TraversalType.Rabbit));
			ecs.AddComponent(entity, EcsEntityComponent.Position(position));
			ecs.AddComponent(entity, EcsEntityComponent.Movement(EntitySettings.RabbitSpeedMovement));

			ecs.AddComponent(entity, EcsEntityComponent.VoronoiRequest(TraversalType.Rabbit, VoronoiGroup.DeadTree));

			ecs.AddComponent(entity, EcsGeneticComponent.Fitness());
			ecs.AddComponent(entity, EcsGeneticComponent.AnimalBehavior());
			ecs.AddComponent(entity, EcsGeneticComponent.EscapeState());
			ecs.AddComponent(entity, EcsGeneticComponent.Hunger(EntitySettings.RabbitEatTime));
			ecs.AddComponent(entity, EcsGeneticComponent.RabbitSense());

			uint brainFsm = CreateBrain(ecs, entity, BrainType.FSM, speciesGenerationData.BrainArchitectures[(int)BrainType.FSM],
				data.Brains[(int)BrainType.FSM]);
			uint brainEscape = CreateBrain(ecs, entity, BrainType.Escape, speciesGenerationData.BrainArchitectures[(int)BrainType.Escape],
				data.Brains[(int)BrainType.Escape]);

			ecs.AddComponent(entity, EcsGeneticComponent.EntityThinking(brainFsm, brainEscape));

			return entity;
		}

		public static uint CreateLion(ECSManager ecs, SpeciesGenerationData speciesGenerationData, SavedAnimal data,
			NodeCoordinateComponent<CoordinateType> position)
		{
			uint entity = ecs.CreateEntity();

			ecs.AddComponent(entity, EcsEntityComponent.EntityType(EntityType.Lion));
			ecs.AddComponent(entity, EcsEntityComponent.Fsm(Behaviours.Idle));
			ecs.AddComponent(entity, EcsEntityComponent.Pathfinding(TraversalType.Lion));
			ecs.AddComponent(entity, EcsEntityComponent.Position(position));
			ecs.AddComponent(entity, EcsEntityComponent.Movement(EntitySettings.LionSpeedMovement));

			ecs.AddComponent(entity, EcsGeneticComponent.Fitness());
			ecs.AddComponent(entity, EcsGeneticComponent.AnimalBehavior());
			ecs.AddComponent(entity, EcsGeneticComponent.LionSense());

			uint brainFsm = CreateBrain(ecs, entity, BrainType.FSM, speciesGenerationData.BrainArchitectures[(int)BrainType.FSM],
				data.Brains[(int)BrainType.FSM]);

			ecs.AddComponent(entity, EcsGeneticComponent.EntityThinking(brainFsm));

			return entity;
		}

		private static uint CreateBrain(ECSManager ecs, uint owner, BrainType brainType, int[] architecture, float[] genes)
		{
			uint brainEntity = ecs.CreateEntity();

			float[] inputs = new float[architecture[0]];
			float[] outputs = new float[architecture[architecture.Length - 1]];

			ecs.AddComponent(brainEntity, EcsGeneticComponent.Brain(brainType));
			ecs.AddComponent(brainEntity, EcsGeneticComponent.NeuralInput(inputs));
			ecs.AddComponent(brainEntity, EcsGeneticComponent.NeuralOutput(outputs));
			ecs.AddComponent(brainEntity, EcsGeneticComponent.NetworkDefinition(architecture));
			ecs.AddComponent(brainEntity, EcsGeneticComponent.NetworkRuntime(architecture));
			ecs.AddComponent(brainEntity, EcsGeneticComponent.Genome((float[])genes.Clone()));

			ecs.AddComponent(brainEntity, EcsEntityComponent.CreateDependency(owner, true));

			return brainEntity;
		}
	}
}