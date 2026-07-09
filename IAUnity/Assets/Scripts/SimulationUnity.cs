using System.IO;
using CitosIALib;
using CitosIALib.Base;
using CitosIALib.Tools;
using UnityEngine;

public class SimulationUnity : MonoBehaviour
{
	private Simulation simulation;
	private bool SimulationInitialized = false;

	[SerializeField] private SimulationLogic logic;
	[SerializeField] private SimulationRenderer rendererSystem;
	[SerializeField] private SimulationUI ui;

	private bool showUI = true;

	private void Start()
	{
		string savePath = Path.Combine(Application.dataPath, "Generations");
		simulation = new Simulation(savePath);
	}

	private void Update()
	{
		if (!SimulationInitialized)
		{
			return;
		}

		HandleShortcuts();

		logic.Tick(Time.deltaTime);
		rendererSystem.Render();
	}

	public void StartSimulation(SimulationSettingsComponent settings)
	{
		simulation.Init(settings);
		logic.Init(simulation);
		rendererSystem.Init(logic);

		SimulationInitialized = true;
	}

	private void OnGUI()
	{
		if (showUI)
		{
			ui.Draw();
		}
	}

	private void OnDestroy()
	{
		logic.Dispose();
	}

	private void HandleShortcuts()
	{
		if (Input.GetKeyDown(KeyCode.F1))
		{
			logic.ChangeCategory(EntityType.Villager);
		}

		if (Input.GetKeyDown(KeyCode.F2))
		{
			logic.ChangeCategory(EntityType.Caravan);
		}

		if (Input.GetKeyDown(KeyCode.F3))
		{
			logic.ChangeCategory(EntityType.Builder);
		}

		if (Input.GetKeyDown(KeyCode.F4))
		{
			logic.ChangeCategory(EntityType.TownCenter);
		}

		if (Input.GetKeyDown(KeyCode.F5))
		{
			logic.ChangeCategory(EntityType.Rabbit);
		}

		if (Input.GetKeyDown(KeyCode.F6))
		{
			logic.ChangeCategory(EntityType.Lion);
		}

		if (Input.GetKeyDown(KeyCode.F9))
		{
			showUI = !showUI;
		}
	}
}