using CitosIALib.ECS.Components;

namespace CitosIALib.Tools
{
	public static class EcsGeneticComponent
	{
		#region Brains

		public static BrainComponent CreateBrainComponent(uint ownerEntity, EntityType species, BrainType type)
		{
			BrainComponent brainComponent = new BrainComponent();
			brainComponent.OwnerEntity = ownerEntity;
			brainComponent.Species = species;
			brainComponent.Type = type;
			return brainComponent;
		}

		public static NeuralInputComponent CreateNeuralInputComponent(float[] values)
		{
			NeuralInputComponent neuralInputComponent = new NeuralInputComponent();
			neuralInputComponent.Values = values;
			return neuralInputComponent;
		}

		public static NeuralOutputComponent CreateNeuralOutputComponent(float[] values)
		{
			NeuralOutputComponent neuralOutputComponent = new NeuralOutputComponent();
			neuralOutputComponent.Values = values;
			return neuralOutputComponent;
		}

		public static NeuralNetworkDefinitionComponent CreateNetworkDefinitionComponent(int[] layerSize)
		{
			NeuralNetworkDefinitionComponent networkDefinitionComponent = new NeuralNetworkDefinitionComponent();
			networkDefinitionComponent.LayerSizes = layerSize;
			return networkDefinitionComponent;
		}

		#endregion

		#region Genetics

		public static FitnessComponent CreateFitnessComponent(bool isAlive, float value)
		{
			FitnessComponent fitnessComponent = new FitnessComponent();
			fitnessComponent.Alive = isAlive;
			fitnessComponent.Value = value;

			return fitnessComponent;
		}

		public static GenomeComponent CreateGenomeComponent(BrainType brainType, float[] value)
		{
			GenomeComponent genomeComponent = new GenomeComponent();
			genomeComponent.BrainType = brainType;
			genomeComponent.Genes = value;
			return genomeComponent;
		}

		#endregion
	}
}