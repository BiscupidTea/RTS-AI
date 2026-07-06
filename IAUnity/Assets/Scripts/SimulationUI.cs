using System.Collections.Generic;
using CitosIALib;
using CitosIALib.Tools;
using CitosIALib.ECS.Components;
using CitosIALib.Save;
using UnityEngine;

public class SimulationUI : MonoBehaviour
{
	public SimulationLogic logic;
	public SimulationUnity simulation;
	private SaveSystem saveSystem => ServiceProvider.Instance.GetService<SaveSystem>();
	private List<int> rabbitGenerations = new List<int>();
	private List<int> lionGenerations = new List<int>();

	private int rabbitGenerationIndex;
	private int lionGenerationIndex;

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
		DrawCategoriesUI();
		DrawSelectedEntityStats();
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

		DrawGenerationSelector("Rabbit Generation", rabbitGenerations, ref rabbitGenerationIndex, ref settings.RabbitGeneration);

		DrawGenerationSelector("Lion Generation", lionGenerations, ref lionGenerationIndex, ref settings.LionGeneration);

		if (GUILayout.Button("Start Simulation"))
		{
			settingsConfirmed = true;
			simulation.StartSimulation(settings);
		}

		GUILayout.EndArea();
	}

	private void DrawCategoriesUI()
	{
		GUILayout.BeginArea(new Rect(Screen.width - 260, 10, 250, 300), GUI.skin.box);

		GUILayout.Label("Categories");

		if (GUILayout.Button("Villager (F1)")) logic.ChangeCategory(EntityType.Villager);
		if (GUILayout.Button("Caravan (F2)")) logic.ChangeCategory(EntityType.Caravan);
		if (GUILayout.Button("Builder (F3)")) logic.ChangeCategory(EntityType.Builder);
		if (GUILayout.Button("TownCenter (F4)")) logic.ChangeCategory(EntityType.TownCenter);
		if (GUILayout.Button("Rabbit (F5)")) logic.ChangeCategory(EntityType.Rabbit);
		if (GUILayout.Button("Lion (F6)")) logic.ChangeCategory(EntityType.Lion);
		GUILayout.Label($"Category: {logic.CurrentSelectionCategory}");
		GUILayout.Label($"Count: {logic.SelectedCategoryEntities.Count}");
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
			GUILayout.Label($"Action: {job.CurrentAction}");
		}

		if (logic.Simulation.Ecs.TryGetComponent(entity, out InventoryComponent inv))
		{
			GUILayout.Space(5);
			GUILayout.Label($"Wood: {inv.Wood}/{inv.MaxWood}");
			GUILayout.Label($"Gold: {inv.Gold}/{inv.MaxGold}");
			GUILayout.Label($"Food: {inv.Food}/{inv.MaxFood}");
		}

		GUILayout.EndArea();
	}

	private void DrawDebugUI()
	{
		GUILayout.BeginArea(new Rect(10, 10, 260, 160), GUI.skin.box);

		GUILayout.Label("Debug");
		GUILayout.Label($"Selected Index: {logic.SelectedEntityIndex}");

		uint selectedEntity = logic.SelectedEntity;

		GUILayout.Space(5);

		if (selectedEntity != 0)
		{
			GUILayout.Label($"Entity ID: {selectedEntity}");

			if (GUILayout.Button("Previous"))
			{
				logic.SelectPreviousEntity();
			}

			if (GUILayout.Button("Next"))
			{
				logic.SelectNextEntity();
			}
		}
		else
		{
			GUILayout.Label("No entity selected");
		}

		GUILayout.EndArea();
	}

	private void RefreshGenerationLists()
	{
		rabbitGenerations = saveSystem.GetGenerations(EntityType.Rabbit);
		lionGenerations = saveSystem.GetGenerations(EntityType.Lion);

		rabbitGenerationIndex = 0;
		lionGenerationIndex = 0;

		settings.RabbitGeneration = 0;
		settings.LionGeneration = 0;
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

	private void DrawGenerationSelector(string label, List<int> generations, ref int index, ref int selectedGeneration)
	{
		GUILayout.Label(label);

		GUILayout.BeginHorizontal();

		if (GUILayout.Button("<", GUILayout.Width(30)))
		{
			if (generations.Count == 0)
			{
				selectedGeneration = 0;
			}
			else
			{
				index--;

				if (index < -1)
				{
					index = generations.Count - 1;
				}
			}
		}

		if (index == -1)
		{
			GUILayout.Label("Start from 0");
			selectedGeneration = 0;
		}
		else
		{
			GUILayout.Label($"Generation {generations[index]}");
			selectedGeneration = generations[index];
		}

		if (GUILayout.Button(">", GUILayout.Width(30)))
		{
			if (generations.Count == 0)
			{
				selectedGeneration = 0;
			}
			else
			{
				index++;

				if (index >= generations.Count)
				{
					index = -1;
				}
			}
		}

		GUILayout.EndHorizontal();
	}
}