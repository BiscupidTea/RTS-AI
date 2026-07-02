using System.IO;
using CitosIALib.Base;
using UnityEngine;

public class SimulationUnity : MonoBehaviour
{
	private Simulation simulation;
	private bool SimulationInitialized = false;

	[SerializeField] private int GenerationToLoad;

	[SerializeField] private SimulationLogic logic;
	[SerializeField] private SimulationRenderer rendererSystem;

	private void Start()
	{
		string savePath = Path.Combine(Application.dataPath, "Generations");
		simulation = new Simulation(savePath);
	}

	private void Update()
	{
		if (!SimulationInitialized) return;

		logic.Tick(Time.deltaTime);
		rendererSystem.Render();
	}

	[ContextMenu("StartSimulation")]
	private void StartSimulation()
	{
		simulation.Init(GenerationToLoad);
		logic.Init(simulation);
		rendererSystem.Init(logic);
		SimulationInitialized = true;
	}

	private void OnGUI()
	{
		if (!SimulationInitialized) return;
			rendererSystem.DrawGUI();
	}

	private void OnDestroy()
	{
		logic.Dispose();
	}
}