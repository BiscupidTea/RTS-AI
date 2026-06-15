using System;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;

namespace CitosIALib.Tools
{
	public static class NeuralNetworkFactory
	{
		public static uint CreateBrain(ECSManager ecs, BrainType brainType, int[] layerSizes)
		{
			uint entity = ecs.CreateEntity();

			NeuralNetworkDefinitionComponent definition = new NeuralNetworkDefinitionComponent();

			definition.LayerSizes = layerSizes;
			int genesCount = CalculateGenomeSize(layerSizes);

			GenomeComponent genome = new GenomeComponent();

			genome.Genes = new float[genesCount];
			Random random = new Random();

			for (int i = 0; i < genesCount; i++)
			{
				genome.Genes[i] = (float)(random.NextDouble() * 2.0 - 1.0);
			}

			NeuralInputComponent input = new NeuralInputComponent();

			input.Values = new float[layerSizes[0]];

			NeuralOutputComponent output = new NeuralOutputComponent();

			output.Values = new float[layerSizes[layerSizes.Length - 1]];

			NeuralRuntimeComponent runtime = new NeuralRuntimeComponent();

			runtime.LayerBuffers = CreateLayerBuffers(layerSizes);

			BrainComponent brain = new BrainComponent();
			brain.Type = brainType;

			FitnessComponent fitness = new FitnessComponent();
			fitness.Value = 0f;

			GenerationComponent generation = new GenerationComponent();
			generation.Generation = 0;

			ecs.AddComponent(entity, definition);
			ecs.AddComponent(entity, genome);
			ecs.AddComponent(entity, input);
			ecs.AddComponent(entity, output);
			ecs.AddComponent(entity, runtime);
			ecs.AddComponent(entity, brain);
			ecs.AddComponent(entity, fitness);
			ecs.AddComponent(entity, generation);

			return entity;
		}

		private static int CalculateGenomeSize(int[] layerSizes)
		{
			int genes = 0;

			for (int layerIndex = 0;
			     layerIndex < layerSizes.Length - 1;
			     layerIndex++)
			{
				int inputs = layerSizes[layerIndex];
				int outputs = layerSizes[layerIndex + 1];

				genes += inputs * outputs;
				genes += outputs;
			}

			return genes;
		}

		private static float[][] CreateLayerBuffers(int[] layerSizes)
		{
			float[][] layers =
				new float[layerSizes.Length][];

			for (int i = 0; i < layerSizes.Length; i++)
			{
				layers[i] =
					new float[layerSizes[i]];
			}

			return layers;
		}
	}
}