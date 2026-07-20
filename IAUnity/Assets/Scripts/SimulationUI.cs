using System.Collections.Generic;
using CitosIALib;
using CitosIALib.ECS.Components;
using CitosIALib.Save;
using CitosIALib.Tools;
using UnityEngine;

public class SimulationUI : MonoBehaviour
{
	public SimulationLogic logic;
	public SimulationUnity simulation;
	private SaveSystem saveSystem => ServiceProvider.Instance.GetService<SaveSystem>();
	private List<int> rabbitGenerations = new List<int>();
	private List<int> lionGenerations = new List<int>();
	private Vector2 entityScroll;

	private string rabbitGenerationText = "0";
	private string lionGenerationText = "0";

	private SimulationSettingsComponent settings = new SimulationSettingsComponent()
	{
		MapWidth = 200,
		MapHeight = 200,
		NodeGap = 1f,

		TreeCount = 900,
		TreeResources = 800,

		GoldMineCount = 100,
		GoldMineResources = 1200,

		FishCount = 200,

		RabbitGeneration = 0,
		LionGeneration = 0
	};

	private bool settingsConfirmed = false;

	public void Draw()
	{
		if (!settingsConfirmed)
		{
			DrawSettingsUI();
			return;
		}

		DrawDebugUI();
		DrawSelectedEntityStats();
		//DrawControlsUI();
	}

	private void DrawSettingsUI()
	{
		if (rabbitGenerations.Count == 0 && lionGenerations.Count == 0)
		{
			RefreshGenerationLists();
		}

		GUILayout.BeginArea(new Rect(10, 10, 300, 400), GUI.skin.box);

		GUILayout.Label("Simulation Settings");

		settings.MapWidth = DrawInt("Map Width", settings.MapWidth);
		settings.MapHeight = DrawInt("Map Height", settings.MapHeight);
		settings.NodeGap = DrawFloat("Node Gap", settings.NodeGap);

		settings.TreeCount = DrawInt("Trees", settings.TreeCount);
		settings.TreeResources = DrawInt("Tree Resources", settings.TreeResources);

		settings.GoldMineCount = DrawInt("Gold Mines", settings.GoldMineCount);
		settings.GoldMineResources = DrawInt("Gold Resources", settings.GoldMineResources);

		settings.FishCount = DrawInt("Fish", settings.FishCount);

		bool rabbitValid = DrawGenerationSelector("Rabbit Generation", rabbitGenerations, ref rabbitGenerationText, ref settings.RabbitGeneration);
		bool lionValid = DrawGenerationSelector("Lion Generation", lionGenerations, ref lionGenerationText, ref settings.LionGeneration);

		GUI.enabled = rabbitValid && lionValid;

		if (GUILayout.Button("Start Simulation"))
		{
			settingsConfirmed = true;
			simulation.StartSimulation(settings);
		}

		GUI.enabled = true;

		GUILayout.EndArea();
	}

	private void DrawControlsUI()
	{
		GUILayout.BeginArea(
			new Rect(Screen.width - 220, Screen.height - 220, 210, 220),
			GUI.skin.box);

		GUILayout.Label("Controls");
		GUILayout.Space(5);
		GUILayout.Label("F1 - Villagers");
		GUILayout.Label("F2 - Caravans");
		GUILayout.Label("F3 - Builders");
		GUILayout.Label("F4 - Town Centers");
		GUILayout.Label("F5 - Rabbits");
		GUILayout.Label("F6 - Lions");
		GUILayout.Space(5);
		GUILayout.Label("F9  - Toggle UI");
		GUILayout.EndArea();
	}

	private void DrawSelectedEntityStats()
	{
		uint entity = logic.SelectedEntity;

		GUILayout.BeginArea(new Rect(10, Screen.height - 220, 280, 210), GUI.skin.box);

		GUILayout.Label("Entity Stats");

		if (entity == 0)
		{
			GUILayout.Label("No entity selected");
			GUILayout.EndArea();
			return;
		}

		GUILayout.Label($"ID: {entity}");
		GUILayout.Space(-5);
		if (logic.Simulation.Ecs.TryGetComponent(entity, out EntityTypeComponent type))
		{
			GUILayout.Label($"Type: {type.EntityType}");
		}

		if (logic.Simulation.Ecs.TryGetComponent(entity, out FSMComponent fsm))
		{
			GUILayout.Label($"State: {fsm.currentBehaviour}");
		}

		if (logic.Simulation.Ecs.TryGetComponent(entity, out JobComponent job))
		{
			GUILayout.Label($"Job: {job.Profession}");
			GUILayout.Space(-5);
			GUILayout.Label($"Action: {job.CurrentAction}");
		}

		if (logic.Simulation.Ecs.TryGetComponent(entity, out InventoryComponent inv))
		{
			GUILayout.Label($"Wood: {inv.Wood}/{inv.MaxWood}");
			GUILayout.Space(-5);
			GUILayout.Label($"Gold: {inv.Gold}/{inv.MaxGold}");
			GUILayout.Space(-5);
			GUILayout.Label($"Food: {inv.Food}/{inv.MaxFood}");
		}

		GUILayout.EndArea();
	}

	private void DrawDebugUI()
	{
		GUILayout.BeginArea(new Rect(10, 10, 280, 300), GUI.skin.box);

		GUILayout.Label($"{logic.CurrentSelectionCategory} ({logic.SelectedCategoryEntities.Count})");

		entityScroll = GUILayout.BeginScrollView(entityScroll);

		for (int i = 0; i < logic.SelectedCategoryEntities.Count; i++)
		{
			uint entity = logic.SelectedCategoryEntities[i];

			string label = entity.ToString();

			if (logic.Simulation.Ecs.TryGetComponent(entity, out FSMComponent fsm))
			{
				label += $" - {fsm.currentBehaviour}";
			}

			GUIStyle style = GUI.skin.button;

			if (i == logic.SelectedEntityIndex)
			{
				style = new GUIStyle(GUI.skin.button);
				style.fontStyle = FontStyle.Bold;
			}

			if (GUILayout.Button(label, style))
			{
				logic.SelectEntity(i);
			}
		}

		GUILayout.EndScrollView();

		GUILayout.EndArea();
	}

	private void RefreshGenerationLists()
	{
		rabbitGenerations = saveSystem.GetGenerations(EntityType.Rabbit);
		lionGenerations = saveSystem.GetGenerations(EntityType.Lion);

		settings.RabbitGeneration = 0;
		settings.LionGeneration = 0;

		rabbitGenerationText = "0";
		lionGenerationText = "0";
	}

	private int DrawInt(string label, int value)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label(label);
		string input = GUILayout.TextField(value.ToString());
		GUILayout.EndHorizontal();

		int parsed;
		if (int.TryParse(input, out parsed))
		{
			return parsed;
		}

		return value;
	}

	private float DrawFloat(string label, float value)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label(label);
		string input = GUILayout.TextField(value.ToString());
		GUILayout.EndHorizontal();

		float parsed;
		if (float.TryParse(input, out parsed))
		{
			return parsed;
		}

		return value;
	}

	private bool DrawGenerationSelector(string label, List<int> generations, ref string generationText, ref int selectedGeneration)
	{
		GUILayout.Label(label);

		GUILayout.BeginHorizontal();

		GUILayout.Label("Generation", GUILayout.Width(80));

		generationText = GUILayout.TextField(generationText, GUILayout.Width(60));

		if (generations.Count > 0)
		{
			if (GUILayout.Button("Latest", GUILayout.Width(60)))
			{
				selectedGeneration = generations[generations.Count - 1];
				generationText = selectedGeneration.ToString();
			}
		}

		GUILayout.EndHorizontal();

		int generation;

		if (!int.TryParse(generationText, out generation))
		{
			GUI.color = Color.red;
			GUILayout.Label("Invalid number");
			GUI.color = Color.white;
			return false;
		}

		if (generation == 0)
		{
			selectedGeneration = 0;

			GUI.color = Color.green;
			GUILayout.Label("New Generation");
			GUI.color = Color.white;

			return true;
		}

		if (generations.Contains(generation))
		{
			selectedGeneration = generation;

			GUI.color = Color.green;
			GUILayout.Label($"Generation {generation} found");
			GUI.color = Color.white;

			return true;
		}

		GUI.color = Color.red;

		if (generations.Count > 0)
		{
			GUILayout.Label($"Generation not found (Latest: {generations[generations.Count - 1]})");
		}
		else
		{
			GUILayout.Label("Generation not found");
		}

		GUI.color = Color.white;

		return false;
	}
}