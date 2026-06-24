using System;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.Factories
{
	public static class GeneticFactory
	{
		private static readonly Random Random = new Random();

		public static void AttachRabbitBrains(ECSManager ecs, uint entity, SavedAnimal animal, SpeciesArchitecture[] architectures)
		{
			SavedBrain fsm = null;
			SavedBrain escape = null;

			if (animal != null && animal.Brains != null)
			{
				for (int i = 0; i < animal.Brains.Length; i++)
				{
					SavedBrain brain = animal.Brains[i];

					if (brain.Type == BrainType.FSM)
					{
						fsm = brain;
					}
					else if (brain.Type == BrainType.Escape)
					{
						escape = brain;
					}
				}
			}

			AttachBrain(ecs, entity, BrainType.FSM, EntityType.Rabbit, fsm, architectures);
			AttachBrain(ecs, entity, BrainType.Escape, EntityType.Rabbit, escape, architectures);
		}

		public static void AttachLionBrains(ECSManager ecs, uint entity, SavedAnimal animal, SpeciesArchitecture[] architectures)
		{
			SavedBrain fsm = null;

			if (animal != null && animal.Brains != null)
			{
				for (int i = 0; i < animal.Brains.Length; i++)
				{
					if (animal.Brains[i].Type == BrainType.FSM)
					{
						fsm = animal.Brains[i];
						break;
					}
				}
			}

			AttachBrain(ecs, entity, BrainType.FSM, EntityType.Lion, fsm, architectures);
		}

		private static void AttachBrain(ECSManager ecs, uint owner, BrainType type, EntityType species, SavedBrain saved,
			SpeciesArchitecture[] architectures)
		{
			uint brainEntity = ecs.CreateEntity();

			int[] layers = GetLayers(type, architectures);

			float[] genes;

			if (saved != null)
			{
				genes = saved.Genes;
			}
			else
			{
				genes = CreateRandomGenes(layers);
			}

			ecs.AddComponent(brainEntity, EcsGeneticComponent.CreateBrainComponent(owner, species, type));
			ecs.AddComponent(brainEntity, EcsGeneticComponent.CreateGenomeComponent(type, genes));
			ecs.AddComponent(brainEntity, EcsGeneticComponent.CreateNetworkDefinitionComponent(layers));
			ecs.AddComponent(brainEntity, EcsGeneticComponent.CreateNeuralInputComponent(new float[layers[0]]));
			ecs.AddComponent(brainEntity, EcsGeneticComponent.CreateNeuralOutputComponent(new float[layers[layers.Length - 1]]));
			ecs.AddComponent(brainEntity, new NeuralRuntimeComponent());
		}

		private static int[] GetLayers(BrainType type, SpeciesArchitecture[] architectures)
		{
			for (int i = 0; i < architectures.Length; i++)
			{
				if (architectures[i].BrainType == type)
				{
					return architectures[i].Layers;
				}
			}

			throw new InvalidOperationException("Architecture not found for brain type: " + type);
		}

		private static float[] CreateRandomGenes(int[] layers)
		{
			int geneCount = GetGeneCount(layers);
			float[] genes = new float[geneCount];

			for (int i = 0; i < genes.Length; i++)
			{
				genes[i] = (float)(Random.NextDouble() * 2.0 - 1.0);
			}

			return genes;
		}

		private static int GetGeneCount(int[] layers)
		{
			int count = 0;

			for (int i = 0; i < layers.Length - 1; i++)
			{
				count += layers[i] * layers[i + 1];
				count += layers[i + 1];
			}

			return count;
		}
	}
}