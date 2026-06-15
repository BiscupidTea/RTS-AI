using System.Collections.Generic;
using System.IO;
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

			EnsureFolders();
		}

		public void SaveRabbitGeneration(RabbitGenerationData data)
		{
			string path = GetRabbitPath(data.Generation);

			using FileStream stream = File.Create(path);
			using BinaryWriter writer = new BinaryWriter(stream);

			writer.Write(SaveConstants.VERSION);
			writer.Write(data.Generation);

			WriteIntArray(writer, data.RabbitFSMLayers);
			WriteGenomes(writer, data.RabbitFSMGenomes);
			
			WriteIntArray(writer, data.RabbitEscapeLayers);
			WriteGenomes(writer, data.RabbitEscapeGenomes);
		}

		public RabbitGenerationData LoadRabbitGeneration(int generation)
		{
			string path = GetRabbitPath(generation);

			using FileStream stream = File.OpenRead(path);
			using BinaryReader reader = new BinaryReader(stream);

			ValidateVersion(reader);

			RabbitGenerationData data = new RabbitGenerationData();

			data.Generation = reader.ReadInt32();

			data.RabbitFSMLayers = ReadIntArray(reader);
			data.RabbitFSMGenomes = ReadGenomes(reader);
			
			data.RabbitEscapeLayers = ReadIntArray(reader);
			data.RabbitEscapeGenomes = ReadGenomes(reader);

			return data;
		}

		public void SaveLionGeneration(LionGenerationData data)
		{
			string path = GetLionPath(data.Generation);

			using FileStream stream = File.Create(path);
			using BinaryWriter writer = new BinaryWriter(stream);

			writer.Write(SaveConstants.VERSION);
			writer.Write(data.Generation);

			WriteIntArray(writer, data.LionFSMLayers);
			WriteGenomes(writer, data.LionFSMGenomes);
		}

		public LionGenerationData LoadLionGeneration(int generation)
		{
			string path = GetLionPath(generation);

			using FileStream stream = File.OpenRead(path);
			using BinaryReader reader = new BinaryReader(stream);

			ValidateVersion(reader);

			LionGenerationData data = new LionGenerationData();

			data.Generation = reader.ReadInt32();

			data.LionFSMLayers = ReadIntArray(reader);
			data.LionFSMGenomes = ReadGenomes(reader);

			return data;
		}

		public bool HasRabbitGeneration(int generation)
		{
			return File.Exists(GetRabbitPath(generation));
		}

		public bool HasLionGeneration(int generation)
		{
			return File.Exists(GetLionPath(generation));
		}

		public List<int> GetRabbitGenerations()
		{
			return GetGenerations(Path.Combine(rootPath, SaveConstants.RABBIT_FOLDER));
		}

		public List<int> GetLionGenerations()
		{
			return GetGenerations(Path.Combine(rootPath, SaveConstants.LION_FOLDER));
		}

		private void EnsureFolders()
		{
			Directory.CreateDirectory(Path.Combine(rootPath, SaveConstants.RABBIT_FOLDER));

			Directory.CreateDirectory(Path.Combine(rootPath, SaveConstants.LION_FOLDER));
		}

		private string GetRabbitPath(int generation)
		{
			return Path.Combine(rootPath, SaveConstants.RABBIT_FOLDER, $"Gen_{generation}{SaveConstants.EXTENSION}");
		}

		private string GetLionPath(int generation)
		{
			return Path.Combine(rootPath, SaveConstants.LION_FOLDER, $"Gen_{generation}{SaveConstants.EXTENSION}");
		}

		private void ValidateVersion(BinaryReader reader)
		{
			int version = reader.ReadInt32();

			if (version != SaveConstants.VERSION)
			{
				throw new InvalidDataException($"Unsupported save version {version}");
			}
		}

		private void WriteGenomes(BinaryWriter writer, SavedGenome[] genomes)
		{
			if (genomes == null)
			{
				writer.Write(0);
				return;
			}

			writer.Write(genomes.Length);

			for (int i = 0; i < genomes.Length; i++)
			{
				WriteGenome(writer, genomes[i]);
			}
		}

		private SavedGenome[] ReadGenomes(BinaryReader reader)
		{
			int count = reader.ReadInt32();

			SavedGenome[] result = new SavedGenome[count];

			for (int i = 0; i < count; i++)
			{
				result[i] = ReadGenome(reader);
			}

			return result;
		}

		private void WriteGenome(BinaryWriter writer, SavedGenome genome)
		{
			writer.Write(genome.Genes.Length);

			for (int i = 0; i < genome.Genes.Length; i++)
			{
				writer.Write(genome.Genes[i]);
			}
		}

		private SavedGenome ReadGenome(BinaryReader reader)
		{
			int count = reader.ReadInt32();

			SavedGenome genome = new SavedGenome();
			genome.Genes = new float[count];

			for (int i = 0; i < count; i++)
			{
				genome.Genes[i] = reader.ReadSingle();
			}

			return genome;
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
			int[] result = new int[count];

			for (int i = 0; i < count; i++)
			{
				result[i] = reader.ReadInt32();
			}

			return result;
		}

		private List<int> GetGenerations(string folder)
		{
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

	}
}