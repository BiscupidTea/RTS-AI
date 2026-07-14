using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class BrainExecutionSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, GenomeComponent> genomeComponents;
		private ConcurrentDictionary<uint, NeuralNetworkDefinitionComponent> definitionComponents;
		private ConcurrentDictionary<uint, NeuralInputComponent> inputComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;
		private ConcurrentDictionary<uint, NeuralRuntimeComponent> runtimeComponents;

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			genomeComponents = EcsManager.GetComponents<GenomeComponent>();
			definitionComponents = EcsManager.GetComponents<NeuralNetworkDefinitionComponent>();
			inputComponents = EcsManager.GetComponents<NeuralInputComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();
			runtimeComponents = EcsManager.GetComponents<NeuralRuntimeComponent>();

			foreach (KeyValuePair<uint, BrainComponent> pair in brainComponents)
			{
				uint brainEntity = pair.Key;

				if (!genomeComponents.ContainsKey(brainEntity))
				{
					continue;
				}

				if (!definitionComponents.ContainsKey(brainEntity))
				{
					continue;
				}

				if (!inputComponents.ContainsKey(brainEntity))
				{
					continue;
				}

				if (!outputComponents.ContainsKey(brainEntity))
				{
					continue;
				}

				if (!runtimeComponents.ContainsKey(brainEntity))
				{
					continue;
				}

				entityExecute.Add(brainEntity);
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityExecute, brainEntity =>
			{
				Evaluate(
					genomeComponents[brainEntity], definitionComponents[brainEntity],
					inputComponents[brainEntity], outputComponents[brainEntity], runtimeComponents[brainEntity]);
			});
		}

		private static void Evaluate(GenomeComponent genome, NeuralNetworkDefinitionComponent definition, NeuralInputComponent inputs,
			NeuralOutputComponent outputs, NeuralRuntimeComponent runtime)
		{
			float[][] layers = runtime.LayerBuffers;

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
						sum += currentLayer[inputIndex] * genome.Genes[geneIndex];
						geneIndex++;
					}

					sum += genome.Genes[geneIndex];
					geneIndex++;

					nextLayer[neuronIndex] = MathF.Tanh(sum);
				}
			}

			float[] lastLayer = layers[definition.LayerSizes.Length - 1];

			for (int i = 0; i < lastLayer.Length; i++)
			{
				outputs.Values[i] = lastLayer[i];
			}
		}

		public override void PostExecute(float deltaTime)
		{
			brainComponents = null;
			genomeComponents = null;
			definitionComponents = null;
			inputComponents = null;
			outputComponents = null;
			runtimeComponents = null;

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			brainComponents = null;
			genomeComponents = null;
			definitionComponents = null;
			inputComponents = null;
			outputComponents = null;
			runtimeComponents = null;
			
			entityExecute = null;
		}
	}
}