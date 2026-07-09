using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib;
using CitosIALib.ECS.Components;
using CitosIALib.Events;
using CitosIALib.Map;
using CitosIALib.Tools;
using UnityEngine;

public class SimulationRenderer : MonoBehaviour
{
	[Header("Agents")]
	[SerializeField] private EntityRenderSettings villager;
	[SerializeField] private EntityRenderSettings builder;
	[SerializeField] private EntityRenderSettings caravan;
	[SerializeField] private EntityRenderSettings rabbit;
	[SerializeField] private EntityRenderSettings lion;

	[Header("Resources")]
	[SerializeField] private EntityRenderSettings tree;
	[SerializeField] private EntityRenderSettings deadTree;
	[SerializeField] private EntityRenderSettings mine;
	[SerializeField] private EntityRenderSettings fish;

	[Header("Buildings")]
	[SerializeField] private EntityRenderSettings townCenter;
	[SerializeField] private EntityRenderSettings tower;
	[SerializeField] private EntityRenderSettings constructionSite;

	[Header("Grid")]
	public Mesh gridMesh;

	public Material plainMaterial;
	public Material mountainMaterial;
	public Material sandMaterial;
	public Material lagoonMaterial;

	private readonly Dictionary<NodeType, List<Matrix4x4>> matricesByType = new Dictionary<NodeType, List<Matrix4x4>>();
	private readonly Dictionary<EntityType, Dictionary<uint, Matrix4x4>> entityMatrices = new Dictionary<EntityType, Dictionary<uint, Matrix4x4>>();
	private readonly Dictionary<uint, EntityType> entityTypesCache = new Dictionary<uint, EntityType>();

	private SimulationLogic logic;
	private EventBus eventBus;

	private GridGraphComponent Graph
	{
		get
		{
			ConcurrentDictionary<uint, GridGraphComponent> graphs =
				logic.Simulation.Ecs.GetComponents<GridGraphComponent>();

			foreach (KeyValuePair<uint, GridGraphComponent> pair in graphs)
			{
				return pair.Value;
			}

			return null;
		}
	}

	public void Init(SimulationLogic simulationLogic)
	{
		logic = simulationLogic;

		eventBus = ServiceProvider.Instance.GetService<EventBus>();
		eventBus.Subscribe<EntityDestroyedEvent>(OnEntityDestroyed);
		eventBus.Subscribe<ComponentAddedEvent<PositionComponent<CoordinateType>>>(OnPositionAdded);
		eventBus.Subscribe<ComponentAddedEvent<EntityTypeComponent>>(OnEntityTypeAdded);

		BuildGridMatrices();
		InitEntityRendering();
	}

	public void Render()
	{
		UpdateEntityMatrices();
		DrawGrid();
		DrawEntities();
		DrawSelectionArrow();
	}

	private void InitEntityRendering()
	{
		entityMatrices.Clear();
		entityTypesCache.Clear();

		ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions =
			logic.Simulation.Ecs.GetComponents<PositionComponent<CoordinateType>>();

		ConcurrentDictionary<uint, EntityTypeComponent> types =
			logic.Simulation.Ecs.GetComponents<EntityTypeComponent>();

		foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> kvp in positions)
		{
			uint entityId = kvp.Key;

			if (!types.TryGetValue(entityId, out EntityTypeComponent typeComponent))
			{
				continue;
			}

			EntityType type = typeComponent.EntityType;

			if (!entityMatrices.ContainsKey(type))
			{
				entityMatrices[type] = new Dictionary<uint, Matrix4x4>();
			}

			EntityRenderSettings settings = GetRenderSettings(type);

			entityTypesCache[entityId] = type;
			entityMatrices[type][entityId] = BuildMatrix(kvp.Value.Position, settings.Height);
		}
	}
	
	private void DrawSelectionArrow()
	{
		uint entity = logic.SelectedEntity;

		if (entity == 0)
		{
			return;
		}

		if (!logic.Simulation.Ecs.TryGetComponent(entity, out PositionComponent<CoordinateType> position))
		{
			return;
		}

		float bounce = Mathf.Sin(Time.time * 3.0f) * 0.4f;

		Vector3 tip = new Vector3(
			position.Position.X,
			3.0f + bounce,
			position.Position.Y);

		Vector3 basePoint = tip + Vector3.up * 6.0f;

		Debug.DrawLine(basePoint, tip, Color.black);

		Vector3 left = tip + new Vector3(-1.0f, 1.5f, 0.0f);
		Vector3 right = tip + new Vector3(1.0f, 1.5f, 0.0f);

		Debug.DrawLine(left, tip, Color.black);
		Debug.DrawLine(right, tip, Color.black);
	}

	private void UpdateEntityMatrices()
	{
		ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions =
			logic.Simulation.Ecs.GetComponents<PositionComponent<CoordinateType>>();

		foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> kvp in positions)
		{
			uint entityId = kvp.Key;

			if (!entityTypesCache.TryGetValue(entityId, out EntityType type))
			{
				continue;
			}

			if (!entityMatrices.TryGetValue(type, out Dictionary<uint, Matrix4x4> matrices))
			{
				continue;
			}

			EntityRenderSettings settings = GetRenderSettings(type);

			matrices[entityId] = BuildMatrix(kvp.Value.Position, settings.Height);
		}
	}

	private void BuildGridMatrices()
	{
		matricesByType.Clear();

		matricesByType[NodeType.Plain] = new List<Matrix4x4>();
		matricesByType[NodeType.Mountain] = new List<Matrix4x4>();
		matricesByType[NodeType.Sand] = new List<Matrix4x4>();
		matricesByType[NodeType.Lagoon] = new List<Matrix4x4>();

		GridGraphComponent graph = Graph;

		foreach (uint nodeEntity in graph.Nodes)
		{
			NodeCoordinateComponent<CoordinateType> coord =
				logic.Simulation.Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);

			NodeTypeComponent type =
				logic.Simulation.Ecs.GetComponent<NodeTypeComponent>(nodeEntity);

			Matrix4x4 matrix = Matrix4x4.TRS(
				new Vector3(coord.Coordinate.X, 0f, coord.Coordinate.Y),
				Quaternion.identity,
				Vector3.one * 0.10f
			);

			matricesByType[type.NodeType].Add(matrix);
		}
	}

	private void DrawGrid()
	{
		int batchSize = 1023;

		DrawByType(NodeType.Plain, plainMaterial, batchSize);
		DrawByType(NodeType.Mountain, mountainMaterial, batchSize);
		DrawByType(NodeType.Sand, sandMaterial, batchSize);
		DrawByType(NodeType.Lagoon, lagoonMaterial, batchSize);
	}

	private void DrawByType(NodeType type, Material material, int batchSize)
	{
		List<Matrix4x4> matrices = matricesByType[type];

		for (int i = 0; i < matrices.Count; i += batchSize)
		{
			int count = Mathf.Min(batchSize, matrices.Count - i);
			Graphics.DrawMeshInstanced(gridMesh, 0, material, matrices.GetRange(i, count));
		}
	}

	private void DrawEntities()
	{
		int batchSize = 1023;

		DrawEntityBatch(EntityType.Villager, villager, batchSize);
		DrawEntityBatch(EntityType.Builder, builder, batchSize);
		DrawEntityBatch(EntityType.Caravan, caravan, batchSize);

		DrawEntityBatch(EntityType.Rabbit, rabbit, batchSize);
		DrawEntityBatch(EntityType.Lion, lion, batchSize);

		DrawEntityBatch(EntityType.Tree, tree, batchSize);
		DrawEntityBatch(EntityType.DeadTree, deadTree, batchSize);
		DrawEntityBatch(EntityType.GoldMine, mine, batchSize);
		DrawEntityBatch(EntityType.Fish, fish, batchSize);

		DrawEntityBatch(EntityType.TownCenter, townCenter, batchSize);
		DrawEntityBatch(EntityType.Tower, tower, batchSize);
		DrawEntityBatch(EntityType.ConstructionSite, constructionSite, batchSize);
	}

	private void DrawEntityBatch(EntityType type, EntityRenderSettings settings, int batchSize)
	{
		if (!entityMatrices.TryGetValue(type, out Dictionary<uint, Matrix4x4> dict))
		{
			return;
		}

		if (dict.Count == 0)
		{
			return;
		}

		List<Matrix4x4> matrices = new List<Matrix4x4>(dict.Values);

		for (int i = 0; i < matrices.Count; i += batchSize)
		{
			int count = Mathf.Min(batchSize, matrices.Count - i);

			Graphics.DrawMeshInstanced(
				settings.Mesh,
				0,
				settings.Material,
				matrices.GetRange(i, count)
			);
		}
	}

	private Matrix4x4 BuildMatrix(CoordinateType pos, float height)
	{
		return Matrix4x4.TRS(
			new Vector3(pos.X, height, pos.Y),
			Quaternion.identity,
			Vector3.one
		);
	}

	private EntityRenderSettings GetRenderSettings(EntityType type)
	{
		switch (type)
		{
			case EntityType.Villager: return villager;
			case EntityType.Builder: return builder;
			case EntityType.Caravan: return caravan;

			case EntityType.Rabbit: return rabbit;
			case EntityType.Lion: return lion;

			case EntityType.Tree: return tree;
			case EntityType.DeadTree: return deadTree;
			case EntityType.GoldMine: return mine;
			case EntityType.Fish: return fish;

			case EntityType.TownCenter: return townCenter;
			case EntityType.Tower: return tower;
			case EntityType.ConstructionSite: return constructionSite;
			default: return null;
		}
	}

	private void OnPositionAdded(in ComponentAddedEvent<PositionComponent<CoordinateType>> evt)
	{
		uint entityId = evt.EntityId;

		if (!logic.Simulation.Ecs.TryGetComponent(entityId, out EntityTypeComponent typeComponent))
		{
			return;
		}

		EntityType type = typeComponent.EntityType;

		if (!entityMatrices.ContainsKey(type))
		{
			entityMatrices[type] = new Dictionary<uint, Matrix4x4>();
		}

		EntityRenderSettings settings = GetRenderSettings(type);

		entityTypesCache[entityId] = type;
		entityMatrices[type][entityId] = BuildMatrix(evt.Component.Position, settings.Height);
	}

	private void OnEntityTypeAdded(in ComponentAddedEvent<EntityTypeComponent> evt)
	{
		uint entityId = evt.EntityId;
		EntityType type = evt.Component.EntityType;

		if (!logic.Simulation.Ecs.TryGetComponent(entityId, out PositionComponent<CoordinateType> position))
		{
			return;
		}

		if (!entityMatrices.ContainsKey(type))
		{
			entityMatrices[type] = new Dictionary<uint, Matrix4x4>();
		}

		EntityRenderSettings settings = GetRenderSettings(type);

		entityTypesCache[entityId] = type;
		entityMatrices[type][entityId] = BuildMatrix(position.Position, settings.Height);
	}

	private void OnEntityDestroyed(in EntityDestroyedEvent evt)
	{
		if (!entityTypesCache.TryGetValue(evt.EntityId, out EntityType type))
		{
			return;
		}

		if (entityMatrices.TryGetValue(type, out Dictionary<uint, Matrix4x4> matrices))
		{
			matrices.Remove(evt.EntityId);
		}

		entityTypesCache.Remove(evt.EntityId);
	}
}