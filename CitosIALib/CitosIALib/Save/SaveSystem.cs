using System;
using System.Collections.Generic;
using System.IO;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.Save
{
	public sealed class SaveSystem : IService
	{
		public bool IsPersistance => false;

		private readonly string rootPath;

		public SaveSystem(string rootPath)
		{
			this.rootPath = rootPath;
			Directory.CreateDirectory(rootPath);
			//Log.LogMessage($"SaveSystem initialized: {rootPath}");
		}

		public void SaveGeneration(SpeciesGenerationData data)
		{
			string folder = GetSpeciesFolder(data.Species);
			Directory.CreateDirectory(folder);

			string path = Path.Combine(folder, $"{SaveConstants.GENERATION_PREFIX}{data.Generation}{SaveConstants.EXTENSION}");

			using FileStream stream = File.Create(path);
			using BinaryWriter writer = new BinaryWriter(stream);

			writer.Write(SaveConstants.VERSION);

			writer.Write((byte)data.Species);
			writer.Write(data.Generation);

			writer.Write(data.AverageFitness);
			writer.Write(data.BestFitness);
			writer.Write(data.GenerationsWithoutImprovement);

			writer.Write(data.MutationRate);
			writer.Write(data.MutationStrength);
			
			writer.Write(data.InitialPopulation);
			writer.Write(data.Survivors);
			writer.Write(data.Dead);
			writer.Write(data.Extinct);
			
			writer.Write(data.BrainArchitectures.Length);

			WriteArchitectures(writer, data.BrainArchitectures);
			WriteAnimals(writer, data.Animals);

			//Log.LogMessage($"[SAVE] Generation {data.Generation} saved for {data.Species}");
		}

		public SpeciesGenerationData LoadGeneration(EntityType species, int generation)
		{
			string path = GetGenerationPath(species, generation);

			if (!File.Exists(path))
			{
				//Log.LogMessage($"[ERROR] File not found: Generation={generation}");
				throw new FileNotFoundException($"Generation file not found: {path}");
			}
			try
			{
				using FileStream stream = File.OpenRead(path);
				using BinaryReader reader = new BinaryReader(stream);
				ValidateVersion(reader);

				SpeciesGenerationData data = new SpeciesGenerationData();

				data.Species = (EntityType)reader.ReadByte();
				data.Generation = reader.ReadInt32();
				
				data.AverageFitness = reader.ReadSingle();
				data.BestFitness = reader.ReadSingle();
				data.GenerationsWithoutImprovement = reader.ReadInt32();

				data.MutationRate = reader.ReadSingle();
				data.MutationStrength = reader.ReadSingle();
				
				data.InitialPopulation = reader.ReadInt32();
				data.Survivors = reader.ReadInt32();
				data.Dead = reader.ReadInt32();
				data.Extinct = reader.ReadBoolean();
				
				int brainCount = reader.ReadInt32();
				data.BrainArchitectures = ReadArchitectures(reader);
				data.Animals = ReadAnimals(reader, brainCount);

				//Log.LogMessage($"[SUCCESS] Generation {generation} loaded for {species}");
				return data;
			}
			catch (EndOfStreamException)
			{
				Log.LogMessage($"[ERROR] Corrupted file (unexpected EOF): Generation={generation}");
				throw;
			}
			catch (Exception ex)
			{
				Log.LogMessage($"[ERROR] Load failed: {ex.Message}");
				throw;
			}
		}

		public SpeciesGenerationData LoadRescueGeneration(EntityType species, int currentGeneration, float rollbackPercentage)
		{
			if (currentGeneration <= 0)
			{
				return LoadGeneration(species, 0);
			}

			int rollback = (int)(currentGeneration * rollbackPercentage);

			if (rollback < 5)
			{
				rollback = 5;
			}

			int minGeneration = currentGeneration - rollback;

			if (minGeneration < 0)
			{
				minGeneration = 0;
			}

			Random random = new Random();

			int generation = random.Next(minGeneration, currentGeneration + 1);

			return LoadGeneration(species, generation);
		}

		public bool HasGeneration(EntityType species, int generation)
		{
			return File.Exists(GetGenerationPath(species, generation));
		}

		public List<int> GetGenerations(EntityType species)
		{
			List<int> result = new List<int>();

			string folder = GetSpeciesFolder(species);

			if (!Directory.Exists(folder))
			{
				return result;
			}

			string[] files = Directory.GetFiles(folder, $"*{SaveConstants.EXTENSION}");

			for (int i = 0; i < files.Length; i++)
			{
				string name = Path.GetFileNameWithoutExtension(files[i]);

				if (!name.StartsWith(SaveConstants.GENERATION_PREFIX))
				{
					continue;
				}

				string generationText = name.Substring(SaveConstants.GENERATION_PREFIX.Length);

				if (!int.TryParse(generationText, out int generation))
				{
					continue;
				}

				result.Add(generation);
			}

			result.Sort();

			return result;
		}

		private string GetSpeciesFolder(EntityType species)
		{
			return Path.Combine(rootPath, species.ToString());
		}

		private string GetGenerationPath(EntityType species, int generation)
		{
			return Path.Combine(GetSpeciesFolder(species), $"{SaveConstants.GENERATION_PREFIX}{generation}{SaveConstants.EXTENSION}");
		}

		private void ValidateVersion(BinaryReader reader)
		{
			int version = reader.ReadInt32();

			if (version != SaveConstants.VERSION)
			{
				throw new InvalidDataException($"Unsupported save version {version}");
			}
		}

		public float[] LoadAverageFitnessHistory(EntityType species, int lastGeneration, int count)
		{
			List<float> history = new List<float>(count);

			int firstGeneration = Math.Max(0, lastGeneration - count + 1);

			for (int generation = firstGeneration; generation <= lastGeneration; generation++)
			{
				if (!HasGeneration(species, generation))
				{
					continue;
				}

				history.Add(LoadAverageFitness(species, generation));
			}

			return history.ToArray();
		}

		private float LoadAverageFitness(EntityType species, int generation)
		{
			string path = GetGenerationPath(species, generation);

			using FileStream stream = File.OpenRead(path);
			using BinaryReader reader = new BinaryReader(stream);

			ValidateVersion(reader);

			reader.ReadByte();
			reader.ReadInt32();

			return reader.ReadSingle();
		}

		private void WriteArchitectures(BinaryWriter writer, int[][] architectures)
		{
			int validCount = 0;

			for (int i = 0; i < architectures.Length; i++)
			{
				if (architectures[i] != null)
				{
					validCount++;
				}
			}

			writer.Write(validCount);

			for (int i = 0; i < architectures.Length; i++)
			{
				if (architectures[i] == null)
				{
					continue;
				}

				writer.Write(i);
				WriteIntArray(writer, architectures[i]);
			}
		}

		private int[][] ReadArchitectures(BinaryReader reader)
		{
			int count = reader.ReadInt32();

			int brainSize = Enum.GetValues(typeof(BrainType)).Length;
			int[][] architectures = new int[brainSize][];

			for (int i = 0; i < count; i++)
			{
				int index = reader.ReadInt32();
				architectures[index] = ReadIntArray(reader);
			}

			return architectures;
		}

		private void WriteAnimals(BinaryWriter writer, SavedAnimal[] animals)
		{
			writer.Write(animals.Length);

			foreach (SavedAnimal savedAnimal in animals)
			{
				WriteAnimal(writer, savedAnimal);
			}
		}

		private SavedAnimal[] ReadAnimals(BinaryReader reader, int brainCount)
		{
			int count = reader.ReadInt32();

			SavedAnimal[] animals = new SavedAnimal[count];

			for (int i = 0; i < count; i++)
			{
				animals[i] = ReadAnimal(reader, brainCount);
			}

			return animals;
		}

		private void WriteAnimal(BinaryWriter writer, SavedAnimal animal)
		{
			int brainCount = 0;

			foreach (float[] t in animal.Brains)
			{
				if (t != null)
				{
					brainCount++;
				}
			}

			writer.Write(brainCount);

			for (int i = 0; i < animal.Brains.Length; i++)
			{
				float[] brain = animal.Brains[i];

				if (brain == null)
				{
					continue;
				}

				writer.Write(i);
				WriteFloatArray(writer, brain);
			}
		}

		private SavedAnimal ReadAnimal(BinaryReader reader, int brainCount)
		{
			SavedAnimal animal = new SavedAnimal();
			animal.Brains = new float[brainCount][];

			int savedBrains = reader.ReadInt32();

			for (int i = 0; i < savedBrains; i++)
			{
				int index = reader.ReadInt32();
				float[] brain = ReadFloatArray(reader);

				animal.Brains[index] = brain;
			}

			return animal;
		}

		private void WriteFloatArray(BinaryWriter writer, float[] values)
		{
			writer.Write(values.Length);

			for (int i = 0; i < values.Length; i++)
			{
				writer.Write(values[i]);
			}
		}

		private float[] ReadFloatArray(BinaryReader reader)
		{
			int count = reader.ReadInt32();

			float[] values = new float[count];

			for (int i = 0; i < count; i++)
			{
				values[i] = reader.ReadSingle();
			}

			return values;
		}

		private void WriteIntArray(BinaryWriter writer, int[] values)
		{
			if (values == null)
			{
				throw new InvalidDataException("Attempted to write null architecture array");
			}

			writer.Write(values.Length);

			for (int i = 0; i < values.Length; i++)
			{
				writer.Write(values[i]);
			}
		}

		private int[] ReadIntArray(BinaryReader reader)
		{
			int count = reader.ReadInt32();

			int[] values = new int[count];

			for (int i = 0; i < count; i++)
			{
				values[i] = reader.ReadInt32();
			}

			return values;
		}
	}
}