using System.Diagnostics;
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
			Console.WriteLine("3 - Export Generations to Unity");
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
					ExportGenerationsToUnity();
					break;

				case "0":
					return;
			}
		}
	}

	private void StartSimulation()
	{
		Console.Clear();
		int rabbitGeneration = GetLastGeneration(EntityType.Rabbit);
		int lionGeneration = GetLastGeneration(EntityType.Lion);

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

			RabbitGeneration = rabbitGeneration,
			LionGeneration = lionGeneration
		};

		Simulation simulation = new Simulation(savePath);
		simulation.Init(settings);

		Console.WriteLine($"Simulation started.");
		Console.WriteLine($"Rabbit generation: {rabbitGeneration}");
		Console.WriteLine($"Lion generation: {lionGeneration}");
		Console.WriteLine();

		float simulationSpeed = 1000f;
		float fixedStep = 0.02f;

		Stopwatch stopwatch = new Stopwatch();
		stopwatch.Start();

		while (true)
		{
			float realDeltaTime = (float)stopwatch.Elapsed.TotalSeconds;
			stopwatch.Restart();

			float simulationTime = realDeltaTime * simulationSpeed;

			while (simulationTime > 0f)
			{
				float deltaTime = MathF.Min(fixedStep, simulationTime);

				simulation.Update(deltaTime);

				simulationTime -= deltaTime;
			}
		}
	}

	private void ShowGeneration()
	{
		EntityType species = EntityType.Rabbit;

		while (true)
		{
			int? generation = SelectGeneration(ref species);

			if (!generation.HasValue)
			{
				return;
			}
			
			Console.Clear();

			while (true)
			{
				SpeciesGenerationData data =
					saveSystem.LoadGeneration(species, generation.Value);

				RefreshConsole();

				Console.WriteLine("====================================");
				Console.WriteLine($"{data.Species} - Generation {data.Generation}");
				Console.WriteLine("====================================");
				Console.WriteLine();

				Console.WriteLine($"Average Fitness : {data.AverageFitness:F2}                                        ");
				Console.WriteLine($"Best Fitness    : {data.BestFitness:F2}                                           ");
				Console.WriteLine();

				Console.WriteLine($"Initial Animals : {data.InitialPopulation}                                        ");
				Console.WriteLine($"Survivors       : {data.Survivors}                                                ");
				Console.WriteLine($"Dead            : {data.Dead}                                                     ");

				if (data.Extinct)
				{
					Console.ForegroundColor = ConsoleColor.Red;
					Console.WriteLine("EXTINCTION                                                                      ");
					Console.ResetColor();
				}
				else
				{
					Console.ForegroundColor = ConsoleColor.Green;
					Console.WriteLine("SURVIVE                                                                         ");
					Console.ResetColor();
				}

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
				Console.WriteLine("[A] Previous generation");
				Console.WriteLine("[D] Next generation");
				Console.WriteLine("[Enter] Generation selector");

				ConsoleKeyInfo key = Console.ReadKey(true);

				List<int> generations = saveSystem.GetGenerations(species);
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

					case ConsoleKey.Enter:
						break;
				}

				break;
			}
		}
	}

	private int? SelectGeneration(ref EntityType species)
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
				Console.WriteLine("No generations found.");
			}
			else
			{
				Console.WriteLine($"Available generations: 0 - {generations[generations.Count - 1]}");
			}

			Console.WriteLine();
			Console.WriteLine("[N] Next animal");
			Console.WriteLine("[B] Back");
			Console.WriteLine();

			Console.Write("Generation: ");

			string text = Console.ReadLine()?.Trim().ToUpper();

			if (text == "B")
			{
				return null;
			}

			if (text == "N")
			{
				species = GetNextSpecies(species);
				generations = saveSystem.GetGenerations(species);
				continue;
			}

			if (!int.TryParse(text, out int generationValue))
			{
				continue;
			}

			if (generations.Contains(generationValue))
			{
				return generationValue;
			}
		}
	}

	private EntityType GetNextSpecies(EntityType species)
	{
		switch (species)
		{
			case EntityType.Rabbit:
				return EntityType.Lion;

			case EntityType.Lion:
				return EntityType.Rabbit;
		}

		return EntityType.Rabbit;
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
	
	private void RefreshConsole()
	{
		Console.SetCursorPosition(0, 0);
	}
	
	private int GetLastGeneration(EntityType species)
	{
		List<int> generations = saveSystem.GetGenerations(species);

		if (generations.Count == 0)
		{
			return 0;
		}

		return generations[generations.Count - 1];
	}
}