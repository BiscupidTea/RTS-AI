using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib;
using CitosIALib.ECS;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;
using UnityEngine;

public class SimulationUnity : MonoBehaviour
{
	private Simulation simulation;

	private IGraph<Node<CoordinateType>> Graph => ServiceProvider.Instance.GetService<IGraph<Node<CoordinateType>>>();
	
	private Dictionary<NodeTypeCost, List<Matrix4x4>> matricesByType = new Dictionary<NodeTypeCost, List<Matrix4x4>>();

	public int seed;
	
	[Header("Agents")]
	public Mesh villagerMesh;
	public Material villagerMaterial;
	public Mesh BuilderMesh;
	public Material BuilderMaterial;
	public Mesh CaravanMesh;
	public Material CaravanMaterial;
	public Mesh BunnyMesh;
	public Material BunnyMaterial;
	public Mesh LionMesh;
	public Material LionMaterial;
	
	[Header("Resources")]
	public Mesh TreeMesh;
	public Material TreeMaterial;
	public Mesh DeadTreeMesh;
	public Material DeadTreeMaterial;
	public Mesh MineMesh;
	public Material MineMaterial;
	
	[Header("Buildings")]
	public Mesh TowerMesh;
	public Material TowerMaterial;
	public Mesh TownCenterMesh;
	public Material TownCenterMaterial;
	
	[Header("Grid")]
	public Mesh gridMesh;
	public Material plainMaterial;
	public Material mountainMaterial;
	public Material sandMaterial;
	public Material lagoonMaterial;
	
	void Start()
	{
		simulation = new Simulation(seed);
		simulation.Init();

		BuildGridMatrices();
	}

	void Update()
	{
		simulation.Update(Time.deltaTime);

		DrawGrid();
		DrawEntities();
	}

	private void OnDestroy()
	{
		simulation.Dispose();
	}
	
	private void BuildGridMatrices()
	{
		matricesByType.Clear();
		matricesByType[NodeTypeCost.Plain] = new List<Matrix4x4>();
		matricesByType[NodeTypeCost.Mountain] = new List<Matrix4x4>();
		matricesByType[NodeTypeCost.Sand] = new List<Matrix4x4>();
		matricesByType[NodeTypeCost.Lagoon] = new List<Matrix4x4>();

		foreach (Node<CoordinateType> cell in Graph)
		{
			NodeTypeCost type = cell.GetNodeType();

			Matrix4x4 matrix = Matrix4x4.TRS(
				new Vector3(cell.GetCoordinate().GetXY()[0], 0f, cell.GetCoordinate().GetXY()[1]),
				Quaternion.Euler(0f, 0f, 0f),
				Vector3.one * 0.10f
			);

			matricesByType[type].Add(matrix);
		}
	}

	private void DrawGrid()
	{
		int batchSize = 1023;

		DrawByType(NodeTypeCost.Plain, plainMaterial, batchSize);
		DrawByType(NodeTypeCost.Mountain, mountainMaterial, batchSize);
		DrawByType(NodeTypeCost.Sand, sandMaterial, batchSize);
		DrawByType(NodeTypeCost.Lagoon, lagoonMaterial, batchSize);
	}
	
	private void DrawByType(NodeTypeCost type, Material material, int batchSize)
	{
		List<Matrix4x4> matrices = matricesByType[type];

		for (int i = 0; i < matrices.Count; i += batchSize)
		{
			int count = Mathf.Min(batchSize, matrices.Count - i);

			Graphics.DrawMeshInstanced(
				gridMesh,
				0,
				material,
				matrices.GetRange(i, count)
			);
		}
	}

	private void DrawEntities()
	{
		List<CoordinateType> entityPositions = simulation.GetEntitiesPositions();
		
		foreach (CoordinateType entities in entityPositions)
		{
			Matrix4x4 matrix = Matrix4x4.TRS(
				new Vector3(entities.GetXY()[0], 1f, entities.GetXY()[1]),
				Quaternion.Euler(0f, 0f, 0f),
				Vector3.one
			);
			Graphics.DrawMesh(
				villagerMesh,
				matrix,
				villagerMaterial,
				0
			);
		}
	}
}