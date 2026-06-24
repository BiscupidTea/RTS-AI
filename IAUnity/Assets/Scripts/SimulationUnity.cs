using CitosIALib.Base;
using UnityEngine;

public class SimulationUnity : MonoBehaviour
{
	private Simulation simulation;

	[SerializeField]
	private int seed;
	
	[SerializeField] private SimulationLogic logic;
	[SerializeField] private SimulationRenderer rendererSystem;

	private void Start()
	{
		simulation = new Simulation(seed);
		
		logic.Init(simulation);
		rendererSystem.Init(logic);
	}

	private void Update()
	{
		logic.Tick(Time.deltaTime);
		rendererSystem.Render();
	}

	[ContextMenu("StartSimulation")]
	private void StartSimulation()
	{
		simulation.InitSimulation();
	}
	
	[ContextMenu("EndSimulation")]
	private void EndSimulation()
	{
		simulation.EndSimulation();
	}

	private void OnGUI()
	{
		rendererSystem.DrawGUI();
	}

	private void OnDestroy()
	{
		logic.Dispose();
	}
}