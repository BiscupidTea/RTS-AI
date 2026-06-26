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
		}

		public void SaveGeneration(SpeciesGenerationData data)
		{
			string folder = Path.Combine(rootPath, data.Species.ToString());

			Directory.CreateDirectory(folder);

			string path = Path.Combine(folder, $"Gen_{data.Generation}{SaveConstants.EXTENSION}");

			using FileStream stream = File.Create(path);
			using BinaryWriter writer = new BinaryWriter(stream);

			writer.Write(SaveConstants.VERSION);

			writer.Write((sbyte)data.Species);
			writer.Write(data.Generation);

			writer.Write(data.PopulationSize);

			writer.Write(data.AverageFitness);

			writer.Write(data.StagnationCounter);

			writer.Write(data.MutationRate);
			writer.Write(data.MutationStrength);

			WriteArchitectures(writer, data.Architectures);

			WriteAnimals(writer, data.Animals);
		}

		public SpeciesGenerationData LoadGeneration(EntityType species, int generation)
		{
			string path = GetGenerationPath(species, generation);

			using FileStream stream = File.OpenRead(path);
			using BinaryReader reader = new BinaryReader(stream);

			ValidateVersion(reader);

			SpeciesGenerationData data = new SpeciesGenerationData();

			data.Species = (EntityType)reader.ReadSByte();
			data.Generation = reader.ReadInt32();
			data.PopulationSize = reader.ReadInt32();
			data.AverageFitness = reader.ReadSingle();
			data.StagnationCounter = reader.ReadInt32();
			data.MutationRate = reader.ReadSingle();
			data.MutationStrength = reader.ReadSingle();
			data.Architectures = ReadArchitectures(reader);
			data.Animals = ReadAnimals(reader);

			return data;
		}

		public bool HasGeneration(EntityType species, int generation)
		{
			return File.Exists(GetGenerationPath(species, generation));
		}
		
		private void WriteArchitectures(BinaryWriter writer, SpeciesArchitecture[] architectures)
		{
			if (architectures == null)
			{
				writer.Write(0);
				return;
			}

			writer.Write(architectures.Length);

			for (int i = 0; i < architectures.Length; i++)
			{
				WriteArchitecture(writer, architectures[i]);
			}
			
			void WriteArchitecture(BinaryWriter writer, SpeciesArchitecture architecture)
			{
				writer.Write((byte)architecture.BrainType);
				WriteIntArray(writer, architecture.Layers);
			}
		}
		
		private SpeciesArchitecture[] ReadArchitectures(BinaryReader reader)
		{
			int count = reader.ReadInt32();
			SpeciesArchitecture[] architectures = new SpeciesArchitecture[count];

			for (int i = 0; i < count; i++)
			{
				architectures[i] = ReadArchitecture(reader);
			}

			return architectures;
			
			SpeciesArchitecture ReadArchitecture(BinaryReader reader)
			{
				SpeciesArchitecture architecture = new SpeciesArchitecture();
				architecture.BrainType = (BrainType)reader.ReadByte();
				architecture.Layers = ReadIntArray(reader);
				return architecture;
			}
		}

		public List<int> GetGenerations(EntityType species)
		{
			string folder = Path.Combine(rootPath, species.ToString());

			List<int> result = new List<int>();

			if (!Directory.Exists(folder))
			{
				return result;
			}

			string[] files = Directory.GetFiles(folder, $"*{SaveConstants.EXTENSION}");

			for (int i = 0; i < files.Length; i++)
			{
				string name = Path.GetFileNameWithoutExtension(files[i]);

				if (!name.StartsWith("Gen_"))
				{
					continue;
				}

				string generationText = name.Substring(4);

				if (!int.TryParse(generationText, out int generation))
				{
					continue;
				}

				result.Add(generation);
			}

			result.Sort();
			return result;
		}

		private string GetGenerationPath(EntityType species, int generation)
		{
			return Path.Combine( rootPath, species.ToString(), $"Gen_{generation}{SaveConstants.EXTENSION}");
		}

		private void ValidateVersion(BinaryReader reader)
		{
			int version = reader.ReadInt32();

			if (version != SaveConstants.VERSION)
			{
				throw new InvalidDataException($"Unsupported save version {version}");
			}
		}

		private void WriteAnimals(BinaryWriter writer, SavedAnimal[] animals)
		{
			if (animals == null)
			{
				writer.Write(0);
				return;
			}

			writer.Write(animals.Length);

			for (int i = 0; i < animals.Length; i++)
			{
				WriteAnimal(writer, animals[i]);
			}
		}

		private SavedAnimal[] ReadAnimals(BinaryReader reader)
		{
			int count = reader.ReadInt32();
			SavedAnimal[] animals = new SavedAnimal[count];

			for (int i = 0; i < count; i++)
			{
				animals[i] = ReadAnimal(reader);
			}

			return animals;
		}

		private void WriteAnimal(BinaryWriter writer, SavedAnimal animal)
		{
			writer.Write(animal.Fitness);
			WriteBrains(writer, animal.Brains);
		}

		private SavedAnimal ReadAnimal(BinaryReader reader)
		{
			SavedAnimal animal = new SavedAnimal();
			animal.Fitness = reader.ReadSingle();
			animal.Brains = ReadBrains(reader);

			return animal;
		}

		private void WriteBrains(BinaryWriter writer, SavedBrain[] brains)
		{
			if (brains == null)
			{
				writer.Write(0);
				return;
			}

			writer.Write(brains.Length);

			for (int i = 0; i < brains.Length; i++)
			{
				WriteBrain(writer, brains[i]);
			}
		}

		private SavedBrain[] ReadBrains(BinaryReader reader)
		{
			int count = reader.ReadInt32();
			SavedBrain[] brains = new SavedBrain[count];

			for (int i = 0; i < count; i++)
			{
				brains[i] = ReadBrain(reader);
			}

			return brains;
		}

		private void WriteBrain(BinaryWriter writer, SavedBrain brain)
		{
			writer.Write((byte)brain.Type);
			WriteFloatArray(writer, brain.Genes);
		}

		private SavedBrain ReadBrain(BinaryReader reader)
		{
			SavedBrain brain = new SavedBrain();
			brain.Type = (BrainType)reader.ReadByte();
			brain.Genes = ReadFloatArray(reader);

			return brain;
		}

		private void WriteFloatArray(BinaryWriter writer, float[] values)
		{
			if (values == null)
			{
				writer.Write(0);
				return;
			}

			writer.Write(values.Length);

			for (int i = 0; i < values.Length; i++)
			{
				writer.Write(values[i]);
			}
		}

		private float[] ReadFloatArray(BinaryReader reader)
		{
			int count =
				reader.ReadInt32();

			float[] values =
				new float[count];

			for (int i = 0; i < count; i++)
			{
				values[i] =
					reader.ReadSingle();
			}

			return values;
		}
		
		private void WriteIntArray(BinaryWriter writer, int[] values)
		{
			if (values == null)
			{
				writer.Write(0);
				return;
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