using System.IO;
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
		ui.Draw();
	}

	private void OnDestroy()
	{
		logic.Dispose();
	}
}