using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.ECS.Systems;
using CitosIALib.Save;

namespace CitosIALib.Tools
{
	public static class EvolutionUtility
	{
		public static SpeciesGenerationData EvolveSpecies(
			EntityType species, 
			ConcurrentDictionary<uint, BrainComponent> brains, 
			ConcurrentDictionary<uint, GenomeComponent> genomes,
			ConcurrentDictionary<uint, FitnessComponent> fitness, 
			ConcurrentDictionary<uint, NeuralNetworkDefinitionComponent> definitions)
		{
			List<AnimalCandidate> population = CollectPopulation(species, brains, genomes, fitness, definitions);

			return null;
		}

		private static List<AnimalCandidate> CollectPopulation(
			EntityType species, 
			ConcurrentDictionary<uint, BrainComponent> brains, 
			ConcurrentDictionary<uint, GenomeComponent> genomes,
			ConcurrentDictionary<uint, FitnessComponent> fitness, 
			ConcurrentDictionary<uint, NeuralNetworkDefinitionComponent> definitions)
		{
			Dictionary<uint, AnimalCandidate> animals = new Dictionary<uint, AnimalCandidate>();

			foreach (KeyValuePair<uint, BrainComponent> pair in brains)
			{
				uint brainEntity = pair.Key;
				BrainComponent brain = pair.Value;

				if (brain.Species != species)
				{
					continue;
				}

				uint owner = brain.OwnerEntity;

				if (!animals.TryGetValue(owner, out AnimalCandidate animal))
				{
					if (!fitness.TryGetValue(owner, out FitnessComponent fitnessComponent))
					{
						continue;
					}
					
					if (!fitnessComponent.Alive)
					{
						continue;
					}

					animal = new AnimalCandidate();
					animal.Entity = owner;
					animal.Fitness = fitnessComponent.Value;

					animals.Add(owner, animal);
				}

				if (!genomes.TryGetValue(brainEntity, out GenomeComponent genome))
				{
					continue;
				}

				if (!definitions.TryGetValue(brainEntity, out NeuralNetworkDefinitionComponent definition))
				{
					continue;
				}

				BrainCandidate brainData = new BrainCandidate();
				brainData.Type = brain.Type;
				brainData.Genes = (float[])genome.Genes.Clone();
				brainData.LayerSizes = (int[])definition.LayerSizes.Clone();
				animal.Brains.Add(brainData);
			}

			return new List<AnimalCandidate>(animals.Values);
		}
	}
}