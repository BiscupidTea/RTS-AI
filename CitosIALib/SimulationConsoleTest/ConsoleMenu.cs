using CitosIALib;
using CitosIALib.Base;
using CitosIALib.ECS.Components;
using CitosIALib.Save;
using CitosIALib.Tools;

public sealed class ConsoleMenu
{
	private readonly string savePath;
	private readonly SaveSystem saveSystem;

	public ConsoleMenu()
	{
		savePath = Path.Combine(Environment.CurrentDirectory, "Generations");
		saveSystem = new SaveSystem(savePath);
	}

	public void Run()
	{
		while (true)
		{
			Console.Clear();

			Console.WriteLine("====================================");
			Console.WriteLine("      Animal Evolution Simulator");
			Console.WriteLine("====================================");
			Console.WriteLine();
			Console.WriteLine("1 - Start Simulation");
			Console.WriteLine("2 - View Generation");
			Console.WriteLine("3 - List Generations");
			Console.WriteLine("4 - Export Generations to Unity");
			Console.WriteLine("0 - Exit");
			Console.WriteLine();

			Console.Write("Option: ");

			string option = Console.ReadLine();

			switch (option)
			{
				case "1":
					StartSimulation();
					break;

				case "2":
					ShowGeneration();
					break;

				case "3":
					ListGenerations();
					break;

				case "4":
					ExportGenerationsToUnity();
					break;

				case "0":
					return;
			}
		}
	}

	private void StartSimulation()
	{
		while (true)
		{
			int? rabbitGeneration = SelectGeneration(EntityType.Rabbit);

			if (!rabbitGeneration.HasValue)
			{
				return;
			}

			int? lionGeneration = SelectGeneration(EntityType.Lion);

			if (!lionGeneration.HasValue)
			{
				return;
			}

			SimulationSettingsComponent settings = new SimulationSettingsComponent()
			{
				MapWidth = 200,
				MapHeight = 200,
				NodeGap = 1f,

				TreeCount = 900,
				TreeResources = 800,

				GoldMineCount = 100,
				GoldMineResources = 1200,

				FishCount = 200,

				RabbitGeneration = rabbitGeneration.Value,
				LionGeneration = lionGeneration.Value
			};

			Simulation simulation = new Simulation(savePath);
			simulation.Init(settings);

			Console.Clear();
			Console.WriteLine("Simulation started.");
			Console.WriteLine();

			while (true)
			{
				simulation.Update(0.016f);
			}
		}
	}

	private void ShowGeneration()
	{
		while (true)
		{
			EntityType? species = SelectSpecies();

			if (!species.HasValue)
			{
				return;
			}

			while (true)
			{
				int? generation = SelectGeneration(species.Value);

				if (!generation.HasValue)
				{
					break;
				}

				while (true)
				{
					SpeciesGenerationData data =
						saveSystem.LoadGeneration(species.Value, generation.Value);

					Console.Clear();

					Console.WriteLine("====================================");
					Console.WriteLine($"{data.Species} - Generation {data.Generation}");
					Console.WriteLine("====================================");
					Console.WriteLine();

					Console.WriteLine($"Average Fitness   : {data.AverageFitness:F2}");
					Console.WriteLine($"Mutation Rate     : {data.MutationRate:F3}");
					Console.WriteLine($"Mutation Strength : {data.MutationStrength:F3}");
					Console.WriteLine($"Animals           : {data.Animals.Length}");
					Console.WriteLine();

					Console.WriteLine("Architectures");
					Console.WriteLine("------------------------------------");

					for (int i = 0; i < data.BrainArchitectures.Length; i++)
					{
						int[] architecture = data.BrainArchitectures[i];

						if (architecture == null)
						{
							continue;
						}

						Console.Write($"{(BrainType)i,-15}");

						for (int j = 0; j < architecture.Length; j++)
						{
							if (j > 0)
							{
								Console.Write(" -> ");
							}

							Console.Write(architecture[j]);
						}

						Console.WriteLine();
					}

					Console.WriteLine();
					Console.WriteLine("Genomes");
					Console.WriteLine("------------------------------------");

					for (int i = 0; i < data.BrainArchitectures.Length; i++)
					{
						int[] architecture = data.BrainArchitectures[i];

						if (architecture == null)
						{
							continue;
						}

						float[] genome = data.Animals[0].Brains[i];

						int expectedGenes = CalculateGenomeSize(architecture);
						int realGenes = genome != null ? genome.Length : 0;

						Console.WriteLine($"{(BrainType)i}");
						Console.WriteLine($"Architecture : {FormatArchitecture(architecture)}");
						Console.WriteLine($"Expected     : {expectedGenes}");
						Console.WriteLine($"Saved        : {realGenes}");

						if (expectedGenes != realGenes)
						{
							Console.WriteLine("WARNING: Genome size mismatch");
						}

						Console.WriteLine();
					}

					Console.WriteLine();
					Console.WriteLine("[Enter] Generation selector");
					Console.WriteLine("[A] Previous generation");
					Console.WriteLine("[D] Next generation");
					Console.WriteLine("[B] Back");

					ConsoleKeyInfo key = Console.ReadKey(true);

					List<int> generations = saveSystem.GetGenerations(species.Value);
					int index = generations.IndexOf(generation.Value);

					switch (key.Key)
					{
						case ConsoleKey.D:
							if (index < generations.Count - 1)
							{
								generation = generations[index + 1];
								continue;
							}

							break;

						case ConsoleKey.A:
							if (index > 0)
							{
								generation = generations[index - 1];
								continue;
							}

							break;

						case ConsoleKey.B:
							break;

						case ConsoleKey.Enter:
							break;
					}

					break;
				}
			}
		}
	}

	private int CalculateGenomeSize(int[] architecture)
	{
		int total = 0;

		for (int i = 0; i < architecture.Length - 1; i++)
		{
			int inputNeurons = architecture[i];
			int outputNeurons = architecture[i + 1];

			int weights = inputNeurons * outputNeurons;
			int bias = outputNeurons;

			total += weights + bias;
		}

		return total;
	}

	private string FormatArchitecture(int[] architecture)
	{
		string result = "";

		for (int i = 0; i < architecture.Length; i++)
		{
			if (i > 0)
			{
				result += " -> ";
			}

			result += architecture[i];
		}

		return result;
	}

	private void ListGenerations()
	{
		Console.Clear();

		PrintGenerations(EntityType.Rabbit);

		Console.WriteLine();

		PrintGenerations(EntityType.Lion);

		Console.WriteLine();
		Console.WriteLine("Press ENTER...");
		Console.ReadLine();
	}

	private void PrintGenerations(EntityType species)
	{
		List<int> generations = saveSystem.GetGenerations(species);

		Console.WriteLine(species);
		Console.WriteLine("----------------");

		if (generations.Count == 0)
		{
			Console.WriteLine("No saved generations.");
			Console.WriteLine("Generation 0 will be created on first simulation.");
			return;
		}

		foreach (int generation in generations)
		{
			Console.WriteLine(generation);
		}
	}

	private EntityType? SelectSpecies()
	{
		while (true)
		{
			Console.Clear();

			Console.WriteLine("====================================");
			Console.WriteLine("Select Species");
			Console.WriteLine("====================================");
			Console.WriteLine();
			Console.WriteLine("1 - Rabbit");
			Console.WriteLine("2 - Lion");
			Console.WriteLine();
			Console.WriteLine("B - Back");
			Console.WriteLine();

			string option = Console.ReadLine()?.Trim().ToUpper();

			switch (option)
			{
				case "1":
					return EntityType.Rabbit;

				case "2":
					return EntityType.Lion;

				case "B":
					return null;
			}
		}
	}

	private int? SelectGeneration(EntityType species)
	{
		List<int> generations = saveSystem.GetGenerations(species);

		while (true)
		{
			Console.Clear();

			Console.WriteLine("====================================");
			Console.WriteLine($"{species} Generations");
			Console.WriteLine("====================================");
			Console.WriteLine();

			if (generations.Count == 0)
			{
				Console.WriteLine("No saved generations found.");
				Console.WriteLine("Generation 0 will be created automatically.");
				Console.WriteLine();
			}
			else
			{
				foreach (int generation in generations)
				{
					Console.WriteLine(generation);
				}

				Console.WriteLine();
			}

			Console.WriteLine("B - Back");
			Console.WriteLine();

			Console.Write("Generation: ");

			string text = Console.ReadLine()?.Trim().ToUpper();

			if (text == "B")
			{
				return null;
			}

			if (!int.TryParse(text, out int generationValue))
			{
				continue;
			}

			if (generations.Count == 0 && generationValue == 0)
			{
				return 0;
			}

			if (!generations.Contains(generationValue))
			{
				continue;
			}

			return generationValue;
		}
	}

	private void ExportGenerationsToUnity()
	{
		string sourcePath = Path.Combine(AppContext.BaseDirectory, "Generations");

		string unityPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "IAUnity", "Assets", "Generations"));

		if (!Directory.Exists(sourcePath))
		{
			Console.WriteLine("Source Generations folder not found.");
			Console.WriteLine("Press ENTER...");
			Console.ReadLine();
			return;
		}

		Console.WriteLine($"Source: {sourcePath}");
		Console.WriteLine($"Destination: {unityPath}");
		
		try
		{
			if (Directory.Exists(unityPath))
			{
				Directory.Delete(unityPath, true);
			}

			CopyDirectory(sourcePath, unityPath);

			Console.WriteLine($"Copied generations to:");
			Console.WriteLine(unityPath);
		}
		catch (Exception exception)
		{
			Console.WriteLine("Export failed.");
			Console.WriteLine(exception.Message);
		}

		Console.WriteLine();
		Console.WriteLine("Press ENTER...");
		Console.ReadLine();
	}

	private void CopyDirectory(string sourceDirectory, string destinationDirectory)
	{
		Directory.CreateDirectory(destinationDirectory);

		string[] files = Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories);

		foreach (string file in files)
		{
			string relativePath = Path.GetRelativePath(sourceDirectory, file);
			string destinationFile = Path.Combine(destinationDirectory, relativePath);

			string destinationFolder = Path.GetDirectoryName(destinationFile);

			if (!Directory.Exists(destinationFolder))
			{
				Directory.CreateDirectory(destinationFolder);
			}

			File.Copy(file, destinationFile, true);
		}
	}
}