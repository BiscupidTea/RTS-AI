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

	[Header("Grid")] public Mesh gridMesh;

	public Material plainMaterial;
	public Material mountainMaterial;
	public Material sandMaterial;
	public Material lagoonMaterial;

	[Header("Ghost")] public Material towerGhostMaterial;

	[SerializeField] private Collider groundCollider;

	private readonly Dictionary<NodeType, List<Matrix4x4>> matricesByType = new Dictionary<NodeType, List<Matrix4x4>>();
	private readonly Dictionary<EntityType, Dictionary<uint, Matrix4x4>> entityMatrices = new Dictionary<EntityType, Dictionary<uint, Matrix4x4>>();
	private readonly Dictionary<uint, EntityType> entityTypesCache = new Dictionary<uint, EntityType>();

	private SimulationLogic logic;
	private EventBus eventBus;

	private GridGraphComponent Graph
	{
		get
		{
			ConcurrentDictionary<uint, GridGraphComponent> graphs = logic.Simulation.Ecs.GetComponents<GridGraphComponent>();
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
		DrawTowerPreview();
	}

	public void DrawGUI()
	{
		DrawControls();
		DrawSelectedEntityArrow();
		DrawSelectedEntityInfo();
		DrawConstructionSitesProgress();
	}

	private void DrawControls()
	{
		GUILayout.BeginArea(new Rect(10, 10, 280, 240), GUI.skin.box);

		GUILayout.Label("Selection");

		GUILayout.Label("F1 = Villagers");
		GUILayout.Label("F2 = Caravans");
		GUILayout.Label("F3 = Builders");
		GUILayout.Label("F4 = Town Centers");

		GUILayout.Space(5);

		GUILayout.Label($"Current: {logic.CurrentSelectionCategory}");
		GUILayout.Label($"Count: {logic.SelectedCategoryEntities.Count}");
		GUILayout.Label("LEFT / RIGHT = Change Entity");

		GUILayout.Space(10);

		GUILayout.BeginHorizontal();

		if (GUILayout.Button("Create Tower"))
		{
			logic.ToggleTowerPlacement();
		}

		if (GUILayout.Button("Split Workers"))
		{
			logic.SplitVillagersJobs();
		}
		
		if (GUILayout.Button("Alarm"))
		{
			logic.SetAlarm();
		}

		GUILayout.EndHorizontal();

		if (logic.IsCreatingTower)
		{
			GUILayout.Label("Select tower position");
		}

		GUILayout.EndArea();
	}

	private void DrawTowerPreview()
	{
		if (!logic.IsCreatingTower)
		{
			return;
		}

		CoordinateType position = logic.CurrentTowerPreviewPosition;
		Matrix4x4 matrix = Matrix4x4.TRS(new Vector3(position.X, 1f, position.Y), Quaternion.identity, Vector3.one);
		Graphics.DrawMesh(tower.Mesh, matrix, towerGhostMaterial, 0);
	}

	private void InitEntityRendering()
	{
		entityMatrices.Clear();
		entityTypesCache.Clear();

		ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions =
			logic.Simulation.Ecs.GetComponents<PositionComponent<CoordinateType>>();
		ConcurrentDictionary<uint, EntityTypeComponent> types = logic.Simulation.Ecs.GetComponents<EntityTypeComponent>();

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

			entityTypesCache[entityId] = type;
			entityMatrices[type][entityId] = BuildMatrix(kvp.Value.Position, GetRenderSettings(type).Height);
		}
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

			Graphics.DrawMeshInstanced(settings.Mesh, 0, settings.Material, matrices.GetRange(i, count));
		}
	}
	
	private Matrix4x4 BuildMatrix(CoordinateType pos, float height)
	{
		return Matrix4x4.TRS(new Vector3(pos.X, height, pos.Y), Quaternion.identity, Vector3.one);
	}

	private void DrawSelectedEntityArrow()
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

		Vector3 worldPosition = new Vector3(position.Position.X, 2.5f, position.Position.Y);
		Vector3 screenPosition = Camera.main.WorldToScreenPoint(worldPosition);

		if (screenPosition.z < 0f)
		{
			return;
		}

		float size = 40f;

		Rect rect = new Rect(screenPosition.x - size * 0.5f, Screen.height - screenPosition.y - size, size, size);
		GUIStyle style = new GUIStyle(GUI.skin.label);

		style.fontSize = 32;
		style.alignment = TextAnchor.MiddleCenter;

		GUI.Label(rect, "▼", style);
	}

	private void DrawSelectedEntityInfo()
	{
		uint entity = logic.SelectedEntity;

		if (entity == 0)
		{
			return;
		}

		if (!logic.Simulation.Ecs.TryGetComponent(entity, out EntityTypeComponent entityType))
		{
			return;
		}

		GUILayout.BeginArea(new Rect(Screen.width - 260, 10, 250, 350), GUI.skin.box);

		GUILayout.Label($"Entity: {entity}");
		GUILayout.Label($"Type: {entityType.EntityType}");

		if (logic.Simulation.Ecs.TryGetComponent(entity, out FSMComponent fsm))
		{
			GUILayout.Label($"State: {fsm.currentBehaviour}");
		}

		if (logic.Simulation.Ecs.TryGetComponent(entity, out JobComponent job))
		{
			GUILayout.Label($"Profession: {job.Profession}");
			GUILayout.Label($"Current Action: {job.CurrentAction}");
		}

		if (logic.Simulation.Ecs.TryGetComponent(entity, out InventoryComponent inventory))
		{
			GUILayout.Space(5);

			GUILayout.Label($"Wood: {inventory.Wood}/{inventory.MaxWood}");
			GUILayout.Label($"Gold: {inventory.Gold}/{inventory.MaxGold}");
			GUILayout.Label($"Food: {inventory.Food}/{inventory.MaxFood}");
		}

		switch (entityType.EntityType)
		{
			case EntityType.Villager:
				DrawVillagerActions(entity);
				break;

			case EntityType.TownCenter:
				DrawTownCenterActions(entity);
				break;
		}

		GUILayout.EndArea();
	}

	private void DrawVillagerActions(uint entity)
	{
		GUILayout.Space(10);

		GUILayout.Label("Actions");

		if (GUILayout.Button("Chop Wood"))
		{
			logic.Simulation.AssignJob(entity, JobType.ChopWood);
		}

		if (GUILayout.Button("Mine Gold"))
		{
			logic.Simulation.AssignJob(entity, JobType.MineGold);
		}

		if (GUILayout.Button("Fish"))
		{
			logic.Simulation.AssignJob(entity, JobType.Fish);
		}
	}

	private void DrawTownCenterActions(uint entity)
	{
		GUILayout.Space(10);

		GUILayout.Label("Create Units");

		if (GUILayout.Button("Create Villager"))
		{
			logic.Simulation.CreateUnit(EntityType.Villager, entity);
		}

		if (GUILayout.Button("Create Builder"))
		{
			logic.Simulation.CreateUnit(EntityType.Builder, entity);
		}

		if (GUILayout.Button("Create Caravan"))
		{
			logic.Simulation.CreateUnit(EntityType.Caravan, entity);
		}
	}

	private void DrawConstructionSitesProgress()
	{
		ConcurrentDictionary<uint, ConstructionProgressComponent> progressComponents =
			logic.Simulation.Ecs.GetComponents<ConstructionProgressComponent>();
		ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions =
			logic.Simulation.Ecs.GetComponents<PositionComponent<CoordinateType>>();

		foreach (KeyValuePair<uint, ConstructionProgressComponent> pair in progressComponents)
		{
			uint entity = pair.Key;

			if (!positions.TryGetValue(entity, out PositionComponent<CoordinateType> position))
			{
				continue;
			}

			ConstructionProgressComponent progress = pair.Value;

			Vector3 worldPosition = new Vector3(position.Position.X, 2.0f, position.Position.Y);
			Vector3 screenPosition = Camera.main.WorldToScreenPoint(worldPosition);

			if (screenPosition.z < 0f)
			{
				continue;
			}

			Rect rect = new Rect(screenPosition.x - 30, Screen.height - screenPosition.y - 15, 60, 20);
			GUI.Label(rect, $"{progress.ProgressPercent:0}%");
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
			NodeCoordinateComponent<CoordinateType> coordinate =
				logic.Simulation.Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);

			NodeTypeComponent type = logic.Simulation.Ecs.GetComponent<NodeTypeComponent>(nodeEntity);

			Matrix4x4 matrix = Matrix4x4.TRS(new Vector3(coordinate.Coordinate.X, 0f, coordinate.Coordinate.Y), Quaternion.identity,
				Vector3.one * 0.10f);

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

	private void OnDestroy()
	{
		if (eventBus != null)
		{
			eventBus.Unsubscribe<EntityDestroyedEvent>(OnEntityDestroyed);
			eventBus.Unsubscribe<ComponentAddedEvent<PositionComponent<CoordinateType>>>(OnPositionAdded);
			eventBus.Unsubscribe<ComponentAddedEvent<EntityTypeComponent>>(OnEntityTypeAdded);
		}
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