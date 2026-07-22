using System;
using System.Collections.Generic;
using CitosIALib.Save;

namespace CitosIALib.Tools
{
	public static class EvolutionArchitectureUtility
	{
		public static EvolutionArchitectureResult GrowArchitectures(Random random, int[][] architectures, SavedAnimal[] animals)
		{
			if (random == null)
			{
				throw new ArgumentNullException(nameof(random));
			}

			if (architectures == null)
			{
				throw new ArgumentNullException(nameof(architectures));
			}

			if (animals == null)
			{
				throw new ArgumentNullException(nameof(animals));
			}

			int[][] oldArchitectures = CloneArchitectures(architectures);
			int[][] newArchitectures = CloneArchitectures(architectures);

			List<int> validBrains = new List<int>();

			for (int i = 0; i < newArchitectures.Length; i++)
			{
				if (newArchitectures[i] != null)
				{
					validBrains.Add(i);
				}
			}

			if (validBrains.Count == 0)
			{
				throw new InvalidOperationException("No valid brains found.");
			}

			ArchitectureGrowth growth = new ArchitectureGrowth();

			growth.BrainIndex = validBrains[random.Next(validBrains.Count)];

			int[] architecture = newArchitectures[growth.BrainIndex];

			if (architecture.Length <= 2)
			{
				throw new InvalidOperationException("Architecture has no hidden layers.");
			}

			double addNeuronChance = GetAddNeuronChance(architecture.Length - 2);

			if (random.NextDouble() < addNeuronChance)
			{
				AddNeuron(random, architecture, ref growth);
			}
			else
			{
				AddLayer(random, newArchitectures, ref growth);
			}

			SavedAnimal[] newAnimals = GrowAnimalGenomes(random, animals, oldArchitectures, newArchitectures, growth);

			return new EvolutionArchitectureResult
			{
				Architectures = newArchitectures,
				Animals = newAnimals
			};
		}

		private static double GetAddNeuronChance(int hiddenLayers)
		{
			if (hiddenLayers <= 1)
			{
				return 0.50;
			}

			if (hiddenLayers == 2)
			{
				return 0.70;
			}

			return 0.75;
		}

		private static void AddNeuron(Random random, int[] architecture, ref ArchitectureGrowth growth)
		{
			int layer = random.Next(1, architecture.Length - 1);
			int amount = random.Next(1, 3);

			architecture[layer] += amount;

			growth.LayerIndex = layer;
			growth.AddedNeurons = amount;
			growth.AddedLayer = false;
		}

		private static void AddLayer(Random random, int[][] architectures, ref ArchitectureGrowth growth)
		{
			int[] oldArchitecture = architectures[growth.BrainIndex];

			int index = random.Next(1, oldArchitecture.Length - 1);
			int neurons = random.Next(2, 6);

			int[] newArchitecture = new int[oldArchitecture.Length + 1];

			for (int i = 0; i < index; i++)
			{
				newArchitecture[i] = oldArchitecture[i];
			}

			newArchitecture[index] = neurons;

			for (int i = index; i < oldArchitecture.Length; i++)
			{
				newArchitecture[i + 1] = oldArchitecture[i];
			}

			architectures[growth.BrainIndex] = newArchitecture;

			growth.LayerIndex = index;
			growth.AddedNeurons = neurons;
			growth.AddedLayer = true;
		}

		private static SavedAnimal[] GrowAnimalGenomes(Random random, SavedAnimal[] animals, int[][] oldArchitectures, int[][] newArchitectures,
			ArchitectureGrowth growth)
		{
			SavedAnimal[] result = new SavedAnimal[animals.Length];

			for (int i = 0; i < animals.Length; i++)
			{
				if (animals[i] == null)
				{
					throw new InvalidOperationException("Animal cannot be null.");
				}

				if (animals[i].Brains == null)
				{
					throw new InvalidOperationException("Animal brains cannot be null.");
				}

				for (int brain = 0; brain < oldArchitectures.Length; brain++)
				{
					if (oldArchitectures[brain] == null)
					{
						continue;
					}

					if (brain >= animals[i].Brains.Length || animals[i].Brains[brain] == null)
					{
						throw new InvalidOperationException(
							$"Missing genome for brain {brain}.");
					}
				}

				SavedAnimal animal = new SavedAnimal();

				animal.Brains = new float[newArchitectures.Length][];

				for (int brain = 0; brain < animal.Brains.Length; brain++)
				{
					if (brain >= animals[i].Brains.Length)
					{
						continue;
					}

					float[] genes = animals[i].Brains[brain];

					if (genes == null)
					{
						throw new InvalidOperationException(
							$"Missing genes for brain {brain}");
					}

					if (brain != growth.BrainIndex)
					{
						animal.Brains[brain] = (float[])genes.Clone();
						continue;
					}

					animal.Brains[brain] = ExpandGenome(random, genes, oldArchitectures[brain], newArchitectures[brain], growth);
				}

				result[i] = animal;
			}

			return result;
		}

		private static float[] ExpandGenome(
			Random random,
			float[] oldGenes,
			int[] oldArchitecture,
			int[] newArchitecture,
			ArchitectureGrowth growth)
		{
			if (growth.AddedLayer)
			{
				return ExpandLayer(
					random,
					oldGenes,
					oldArchitecture,
					newArchitecture,
					growth);
			}

			return ExpandNeurons(
				random,
				oldGenes,
				oldArchitecture,
				newArchitecture);
		}

		private static float[] ExpandNeurons(Random random, float[] oldGenes, int[] oldArchitecture, int[] newArchitecture)
		{
			float[] genes = new float[CalculateGenomeSize(newArchitecture)];

			int oldOffset = 0;
			int newOffset = 0;

			for (int layer = 0; layer < newArchitecture.Length - 1; layer++)
			{
				int oldInputs = oldArchitecture[layer];
				int oldOutputs = oldArchitecture[layer + 1];

				int newInputs = newArchitecture[layer];
				int newOutputs = newArchitecture[layer + 1];

				int expectedOldOffset = oldInputs * oldOutputs + oldOutputs;

				if (oldOffset + expectedOldOffset > oldGenes.Length)
				{
					throw new InvalidOperationException(
						"ExpandNeurons failed.\n" +
						"\n" +
						"Layer: " + layer + "\n" +
						"OldArchitecture: " + string.Join(",", oldArchitecture) + "\n" +
						"NewArchitecture: " + string.Join(",", newArchitecture) + "\n" +
						"\n" +
						"OldInputs: " + oldInputs + "\n" +
						"OldOutputs: " + oldOutputs + "\n" +
						"NewInputs: " + newInputs + "\n" +
						"NewOutputs: " + newOutputs + "\n" +
						"\n" +
						"OldOffset: " + oldOffset + "\n" +
						"NewOffset: " + newOffset + "\n" +
						"\n" +
						"OldGenesLength: " + oldGenes.Length + "\n" +
						"ExpectedOldGenome: " + CalculateGenomeSize(oldArchitecture) + "\n" +
						"ExpectedNewGenome: " + CalculateGenomeSize(newArchitecture));
				}

				CopyExpandedLayer(
					random,
					oldGenes,
					genes,
					ref oldOffset,
					ref newOffset,
					oldInputs,
					oldOutputs,
					newInputs,
					newOutputs);
			}

			return genes;
		}

		private static float[] ExpandLayer(
			Random random,
			float[] oldGenes,
			int[] oldArchitecture,
			int[] newArchitecture,
			ArchitectureGrowth growth)
		{
			float[] newGenes = new float[CalculateGenomeSize(newArchitecture)];

			int oldOffset = 0;
			int newOffset = 0;
			int oldLayer = 0;

			for (int newLayer = 0; newLayer < newArchitecture.Length - 1; newLayer++)
			{
				// Primera mitad de la nueva conexión
				if (newLayer == growth.LayerIndex - 1)
				{
					int inputs = newArchitecture[newLayer];
					int outputs = newArchitecture[newLayer + 1];

					WriteRandomLayer(
						random,
						newGenes,
						ref newOffset,
						inputs,
						outputs);

					oldOffset += oldArchitecture[oldLayer] * oldArchitecture[oldLayer + 1];
					oldOffset += oldArchitecture[oldLayer + 1];

					oldLayer++;

					continue;
				}

				// Segunda mitad de la nueva conexión
				if (newLayer == growth.LayerIndex)
				{
					int inputs = newArchitecture[newLayer];
					int outputs = newArchitecture[newLayer + 1];

					WriteRandomLayer(
						random,
						newGenes,
						ref newOffset,
						inputs,
						outputs);

					continue;
				}

				int oldInputs = oldArchitecture[oldLayer];
				int oldOutputs = oldArchitecture[oldLayer + 1];

				CopyLayerExact(
					oldGenes,
					newGenes,
					ref oldOffset,
					ref newOffset,
					oldInputs,
					oldOutputs);

				oldLayer++;
			}

			return newGenes;
		}

		private static void CopyLayerExact(
			float[] oldGenes,
			float[] newGenes,
			ref int oldOffset,
			ref int newOffset,
			int inputs,
			int outputs)
		{
			int weights = inputs * outputs;

			for (int i = 0; i < weights; i++)
			{
				newGenes[newOffset++] = oldGenes[oldOffset++];
			}

			for (int i = 0; i < outputs; i++)
			{
				newGenes[newOffset++] = oldGenes[oldOffset++];
			}
		}

		private static void WriteRandomLayer(
			Random random,
			float[] genes,
			ref int offset,
			int inputs,
			int outputs)
		{
			int weights = inputs * outputs;

			for (int i = 0; i < weights; i++)
			{
				genes[offset++] = RandomRange(random, -1f, 1f);
			}

			for (int i = 0; i < outputs; i++)
			{
				genes[offset++] = RandomRange(random, -1f, 1f);
			}
		}

		private static void CopyExpandedLayer(Random random, float[] oldGenes, float[] newGenes, ref int oldOffset, ref int newOffset, int oldInputs,
			int oldOutputs, int newInputs, int newOutputs)
		{
			if (newOffset > newGenes.Length)
			{
				throw new InvalidOperationException("New offset outside genome.");
			}

			if (oldOffset > oldGenes.Length)
			{
				throw new InvalidOperationException("Old offset outside genome.");
			}

			for (int input = 0; input < newInputs; input++)
			{
				for (int output = 0; output < newOutputs; output++)
				{
					if (input < oldInputs && output < oldOutputs)
					{
						int index = oldOffset + input * oldOutputs + output;
						newGenes[newOffset] = oldGenes[index];
					}
					else
					{
						newGenes[newOffset] = RandomRange(random, -1f, 1f);
					}

					newOffset++;
				}
			}

			for (int output = 0; output < newOutputs; output++)
			{
				if (output < oldOutputs)
				{
					int index = oldOffset + oldInputs * oldOutputs + output;

					if (index < 0 || index >= oldGenes.Length)
					{
						throw new InvalidOperationException(
							"Bias index overflow.\n" +
							"Index=" + index + "\n" +
							"OldGenesLength=" + oldGenes.Length + "\n" +
							"OldOffset=" + oldOffset + "\n" +
							"OldInputs=" + oldInputs + "\n" +
							"OldOutputs=" + oldOutputs + "\n" +
							"Output=" + output);
					}

					newGenes[newOffset] = oldGenes[index];
				}
				else
				{
					newGenes[newOffset] = RandomRange(random, -1f, 1f);
				}

				newOffset++;
			}

			oldOffset += oldInputs * oldOutputs + oldOutputs;
		}

		private static int CalculateGenomeSize(int[] architecture)
		{
			int total = 0;

			for (int i = 0; i < architecture.Length - 1; i++)
			{
				total +=
					architecture[i] * architecture[i + 1] +
					architecture[i + 1];
			}

			return total;
		}

		private static float RandomRange(Random random, float min, float max)
		{
			return (float)(random.NextDouble() * (max - min) + min);
		}

		private static int[][] CloneArchitectures(int[][] architectures)
		{
			int[][] clone = new int[architectures.Length][];

			for (int i = 0; i < architectures.Length; i++)
			{
				if (architectures[i] != null)
				{
					clone[i] = (int[])architectures[i].Clone();
				}
			}

			return clone;
		}

		public struct ArchitectureGrowth
		{
			public int BrainIndex;
			public int LayerIndex;
			public int AddedNeurons;
			public bool AddedLayer;
		}

		public sealed class EvolutionArchitectureResult
		{
			public int[][] Architectures;
			public SavedAnimal[] Animals;
		}
	}
}