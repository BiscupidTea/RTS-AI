using System;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.Tools
{
	public static class EcsGeneticComponent
	{
		#region Brains

		public static EntityThinkingComponent EntityThinking(uint brainFsmEntity = 0, uint brainEscapeEntity = 0)
		{
			EntityThinkingComponent entityThinkingComponent = new EntityThinkingComponent();
			
			entityThinkingComponent.Brains = new uint[Enum.GetValues(typeof(BrainType)).Length];
			
			entityThinkingComponent.Brains[(int)BrainType.FSM] = brainFsmEntity;
			entityThinkingComponent.Brains[(int)BrainType.Escape] = brainEscapeEntity;

			return entityThinkingComponent;
		}

		public static BrainComponent Brain(BrainType type)
		{
			BrainComponent brainComponent = new BrainComponent();
			brainComponent.Type = type;
			return brainComponent;
		}

		public static NeuralInputComponent NeuralInput(float[] values)
		{
			NeuralInputComponent neuralInputComponent = new NeuralInputComponent();
			neuralInputComponent.Values = values;
			return neuralInputComponent;
		}

		public static NeuralOutputComponent NeuralOutput(float[] values)
		{
			NeuralOutputComponent neuralOutputComponent = new NeuralOutputComponent();
			neuralOutputComponent.Values = values;
			return neuralOutputComponent;
		}

		public static NeuralNetworkDefinitionComponent NetworkDefinition(int[] layerSize)
		{
			NeuralNetworkDefinitionComponent networkDefinitionComponent = new NeuralNetworkDefinitionComponent();
			networkDefinitionComponent.LayerSizes = layerSize;
			return networkDefinitionComponent;
		}

		public static NeuralRuntimeComponent NetworkRuntime(int[] architecture)
		{
			NeuralRuntimeComponent runtime = new NeuralRuntimeComponent();

			runtime.LayerBuffers = new float[architecture.Length][];

			for (int i = 0; i < architecture.Length; i++)
			{
				runtime.LayerBuffers[i] = new float[architecture[i]];
			}

			return runtime;
		}

		#endregion

		#region Genetics

		public static FitnessComponent Fitness()
		{
			FitnessComponent fitnessComponent = new FitnessComponent();
			fitnessComponent.Alive = true;
			fitnessComponent.Value = 0;

			return fitnessComponent;
		}

		public static GenomeComponent Genome(float[] value)
		{
			GenomeComponent genomeComponent = new GenomeComponent();
			genomeComponent.Genes = value;
			return genomeComponent;
		}

		#endregion

		#region Behaviors

		public static AnimalBehaviourComponent AnimalBehavior()
		{
			AnimalBehaviourComponent animalBehaviourComponent = new AnimalBehaviourComponent();
			animalBehaviourComponent.Behaviour = AnimalBehaviourType.None;
			return animalBehaviourComponent;
		}

		public static EscapeStateComponent<CoordinateType> EscapeState()
		{
			EscapeStateComponent<CoordinateType> escapeStateComponent = new EscapeStateComponent<CoordinateType>();
			escapeStateComponent.PendingEvaluation = false;
			return escapeStateComponent;
		}

		public static HungerComponent Hunger(float eatDuration)
		{
			HungerComponent hungerComponent = new HungerComponent();
			hungerComponent.EatDuration = eatDuration;
			hungerComponent.EatTimer = 0;
			return hungerComponent;
		}
		
		public static RabbitSenseComponent RabbitSense()
		{
			RabbitSenseComponent rabbitSense = new RabbitSenseComponent();
			return rabbitSense;
		}
		
		public static LionSenseComponent LionSense()
		{
			LionSenseComponent lionSense = new LionSenseComponent();
			return lionSense;
		}

		#endregion
	}
}