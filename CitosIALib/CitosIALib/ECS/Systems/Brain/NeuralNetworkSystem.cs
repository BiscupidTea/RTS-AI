using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class NeuralNetworkSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, GenomeComponent> genomeComponents;
		private ConcurrentDictionary<uint, NeuralNetworkDefinitionComponent> definitionComponents;
		private ConcurrentDictionary<uint, NeuralInputComponent> inputComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;
		private ConcurrentDictionary<uint, NeuralRuntimeComponent> runtimeComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			genomeComponents = EcsManager.GetComponents<GenomeComponent>();
			definitionComponents = EcsManager.GetComponents<NeuralNetworkDefinitionComponent>();
			inputComponents = EcsManager.GetComponents<NeuralInputComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();
			runtimeComponents = EcsManager.GetComponents<NeuralRuntimeComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(genomeComponents, pair =>
			{
				uint entity = pair.Key;

				if (!definitionComponents.TryGetValue(entity, out NeuralNetworkDefinitionComponent definition))
				{
					return;
				}

				if (!inputComponents.TryGetValue(entity, out NeuralInputComponent inputs))
				{
					return;
				}

				if (!outputComponents.TryGetValue(entity, out NeuralOutputComponent outputs))
				{
					return;
				}

				if (!runtimeComponents.TryGetValue(entity, out NeuralRuntimeComponent runtime))
				{
					return;
				}

				Evaluate(pair.Value, definition, inputs, outputs, runtime);
			});
		}

		private static void Evaluate(GenomeComponent genome, NeuralNetworkDefinitionComponent definition, NeuralInputComponent inputs,
			NeuralOutputComponent outputs, NeuralRuntimeComponent runtime)
		{
			float[][] layers = runtime.LayerBuffers;

			if (inputs.Values.Length != definition.LayerSizes[0])
			{
				return;
			}
			
			for (int i = 0; i < inputs.Values.Length; i++)
			{
				layers[0][i] = inputs.Values[i];
			}

			int geneIndex = 0;

			for (int layerIndex = 0; layerIndex < definition.LayerSizes.Length - 1; layerIndex++)
			{
				float[] currentLayer = layers[layerIndex];
				float[] nextLayer = layers[layerIndex + 1];

				for (int neuronIndex = 0; neuronIndex < nextLayer.Length; neuronIndex++)
				{
					float sum = 0f;

					for (int inputIndex = 0; inputIndex < currentLayer.Length; inputIndex++)
					{
						float weight = genome.Genes[geneIndex++];

						sum += currentLayer[inputIndex] * weight;
					}

					float bias = genome.Genes[geneIndex++];
					sum += bias;

					nextLayer[neuronIndex] = MathF.Tanh(sum);
				}
			}

			int outputLayerIndex = definition.LayerSizes.Length - 1;

			float[] lastLayer = layers[outputLayerIndex];

			for (int i = 0; i < lastLayer.Length; i++)
			{
				outputs.Values[i] = lastLayer[i];
			}
		}

		public override void PostExecute(float deltaTime)
		{
			genomeComponents = null;
			definitionComponents = null;
			inputComponents = null;
			outputComponents = null;
			runtimeComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}