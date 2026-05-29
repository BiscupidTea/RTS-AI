using UnityEngine;

public class SimulationUnity : MonoBehaviour
{
	[SerializeField]
	private SimulationLogic logic;

	[SerializeField]
	private SimulationRenderer rendererSystem;

	private void Start()
	{
		logic.Init();
		rendererSystem.Init(logic);
	}

	private void Update()
	{
		logic.Tick(Time.deltaTime);
		rendererSystem.Render();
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