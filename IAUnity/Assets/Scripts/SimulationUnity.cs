using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib;
using CitosIALib.ECS.Components;
using CitosIALib.Events;
using CitosIALib.Map;
using CitosIALib.Tools;
using UnityEngine;

public class SimulationUnity : MonoBehaviour
{
	private Simulation simulation;
	private EventBus eventBus;

	private readonly List<uint> villagerEntities = new List<uint>();
	private int selectedVillagerIndex = -1;
	private uint townCenterEntity;

	private readonly Dictionary<NodeType, List<Matrix4x4>> matricesByType = new Dictionary<NodeType, List<Matrix4x4>>();
	private readonly Dictionary<EntityType, Dictionary<uint, Matrix4x4>> entityMatrices = new Dictionary<EntityType, Dictionary<uint, Matrix4x4>>();
	private readonly Dictionary<uint, EntityType> entityTypesCache = new Dictionary<uint, EntityType>();

	public int seed;

	[Header("Agents")] public Mesh villagerMesh;
	public Material villagerMaterial;

	public Mesh BuilderMesh;
	public Material BuilderMaterial;

	public Mesh CaravanMesh;
	public Material CaravanMaterial;

	public Mesh BunnyMesh;
	public Material BunnyMaterial;

	public Mesh LionMesh;
	public Material LionMaterial;

	[Header("Resources")] public Mesh TreeMesh;
	public Material TreeMaterial;

	public Mesh DeadTreeMesh;
	public Material DeadTreeMaterial;

	public Mesh MineMesh;
	public Material MineMaterial;

	public Mesh FishMesh;
	public Material FishMaterial;

	[Header("Buildings")] public Mesh TownCenterMesh;
	public Material TownCenterMaterial;

	public Mesh TowerMesh;
	public Material TowerMaterial;

	[Header("Grid")] public Mesh gridMesh;

	public Material plainMaterial;
	public Material mountainMaterial;
	public Material sandMaterial;
	public Material lagoonMaterial;

	private GridGraphComponent Graph
	{
		get
		{
			ConcurrentDictionary<uint, GridGraphComponent> graphs =
				simulation.Ecs.GetComponents<GridGraphComponent>();

			foreach (KeyValuePair<uint, GridGraphComponent> pair in graphs)
			{
				return pair.Value;
			}

			return null;
		}
	}

	private void Start()
	{
		simulation = new Simulation(seed);
		simulation.Init();

		eventBus =
			ServiceProvider.Instance.GetService<EventBus>();

		eventBus.Subscribe<EntityDestroyedEvent>(OnEntityDestroyed);

		eventBus.Subscribe<ComponentAddedEvent<PositionComponent<CoordinateType>>>(
			OnPositionAdded);

		eventBus.Subscribe<ComponentAddedEvent<EntityTypeComponent>>(
			OnEntityTypeAdded);

		CacheVillagers();
		CacheTownCenter();

		BuildGridMatrices();
		InitEntityRendering();
	}

	private void Update()
	{
		HandleInput();

		simulation.Update(Time.deltaTime);

		UpdateEntityMatrices();

		DrawGrid();
		DrawEntities();
	}

	private void OnDestroy()
	{
		if (eventBus != null)
		{
			eventBus.Unsubscribe<EntityDestroyedEvent>(OnEntityDestroyed);

			eventBus.Unsubscribe<ComponentAddedEvent<PositionComponent<CoordinateType>>>(
				OnPositionAdded);

			eventBus.Unsubscribe<ComponentAddedEvent<EntityTypeComponent>>(
				OnEntityTypeAdded);
		}

		simulation.Dispose();
	}

	private void OnEntityDestroyed(in EntityDestroyedEvent evt)
	{
		if (!entityTypesCache.TryGetValue(evt.EntityId, out EntityType type))
		{
			return;
		}

		if (entityMatrices.TryGetValue(type, out Dictionary<uint, Matrix4x4> dict))
		{
			dict.Remove(evt.EntityId);
		}

		entityTypesCache.Remove(evt.EntityId);

		villagerEntities.Remove(evt.EntityId);

		if (townCenterEntity == evt.EntityId)
		{
			townCenterEntity = 0;
		}
	}

	private void OnPositionAdded(
		in ComponentAddedEvent<PositionComponent<CoordinateType>> evt)
	{
		uint entityId = evt.EntityId;

		if (!simulation.Ecs.TryGetComponent(
			    entityId,
			    out EntityTypeComponent typeComponent))
		{
			return;
		}

		EntityType type =
			typeComponent.EntityType;

		if (!entityMatrices.ContainsKey(type))
		{
			entityMatrices[type] =
				new Dictionary<uint, Matrix4x4>();
		}

		entityTypesCache[entityId] = type;

		entityMatrices[type][entityId] =
			BuildMatrix(evt.Component.Position);
	}

	private void OnEntityTypeAdded(in ComponentAddedEvent<EntityTypeComponent> evt)
	{
		uint entityId = evt.EntityId;

		EntityType type =
			evt.Component.EntityType;

		if (type == EntityType.Villager)
		{
			villagerEntities.Add(entityId);

			if (selectedVillagerIndex == -1)
			{
				selectedVillagerIndex = 0;
			}
		}

		if (type == EntityType.TownCenter)
		{
			townCenterEntity = entityId;
		}

		if (!simulation.Ecs.TryGetComponent(
			    entityId,
			    out PositionComponent<CoordinateType> position))
		{
			return;
		}

		if (!entityMatrices.ContainsKey(type))
		{
			entityMatrices[type] =
				new Dictionary<uint, Matrix4x4>();
		}

		entityTypesCache[entityId] = type;

		entityMatrices[type][entityId] =
			BuildMatrix(position.Position);
	}

	private void UpdateEntityMatrices()
	{
		ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions =
			simulation.Ecs.GetComponents<PositionComponent<CoordinateType>>();

		foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> kvp in positions)
		{
			uint entityId =
				kvp.Key;

			if (!entityTypesCache.TryGetValue(entityId, out EntityType type))
			{
				continue;
			}

			if (!entityMatrices.TryGetValue(type, out Dictionary<uint, Matrix4x4> matrices))
			{
				continue;
			}

			Matrix4x4 newMatrix =
				BuildMatrix(kvp.Value.Position);

			matrices[entityId] = newMatrix;
		}
	}

	private void InitEntityRendering()
	{
		entityMatrices.Clear();
		entityTypesCache.Clear();

		ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions =
			simulation.Ecs.GetComponents<PositionComponent<CoordinateType>>();

		ConcurrentDictionary<uint, EntityTypeComponent> types =
			simulation.Ecs.GetComponents<EntityTypeComponent>();

		foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> kvp in positions)
		{
			uint entityId =
				kvp.Key;

			if (!types.TryGetValue(entityId, out EntityTypeComponent typeComponent))
			{
				continue;
			}

			EntityType type =
				typeComponent.EntityType;

			if (!entityMatrices.ContainsKey(type))
			{
				entityMatrices[type] =
					new Dictionary<uint, Matrix4x4>();
			}

			entityTypesCache[entityId] = type;

			entityMatrices[type][entityId] =
				BuildMatrix(kvp.Value.Position);
		}
	}

	private void DrawEntities()
	{
		int batchSize = 1023;

		DrawEntityBatch(EntityType.Villager, villagerMesh, villagerMaterial, batchSize);
		DrawEntityBatch(EntityType.Builder, BuilderMesh, BuilderMaterial, batchSize);
		DrawEntityBatch(EntityType.Caravan, CaravanMesh, CaravanMaterial, batchSize);
		DrawEntityBatch(EntityType.Rabbit, BunnyMesh, BunnyMaterial, batchSize);
		DrawEntityBatch(EntityType.Lion, LionMesh, LionMaterial, batchSize);

		DrawEntityBatch(EntityType.Tree, TreeMesh, TreeMaterial, batchSize);
		DrawEntityBatch(EntityType.DeadTree, DeadTreeMesh, DeadTreeMaterial, batchSize);
		DrawEntityBatch(EntityType.GoldMine, MineMesh, MineMaterial, batchSize);
		DrawEntityBatch(EntityType.Fish, FishMesh, FishMaterial, batchSize);

		DrawEntityBatch(EntityType.TownCenter, TownCenterMesh, TownCenterMaterial, batchSize);
		DrawEntityBatch(EntityType.Tower, TowerMesh, TowerMaterial, batchSize);
	}

	private void DrawEntityBatch(EntityType type, Mesh mesh, Material material, int batchSize)
	{
		if (!entityMatrices.TryGetValue(type, out Dictionary<uint, Matrix4x4> dict))
		{
			return;
		}

		if (dict.Count == 0)
		{
			return;
		}

		List<Matrix4x4> matrices =
			new List<Matrix4x4>(dict.Values);

		for (int i = 0; i < matrices.Count; i += batchSize)
		{
			int count =
				Mathf.Min(batchSize, matrices.Count - i);

			Graphics.DrawMeshInstanced(
				mesh,
				0,
				material,
				matrices.GetRange(i, count));
		}
	}

	private Matrix4x4 BuildMatrix(CoordinateType pos)
	{
		return Matrix4x4.TRS(
			new Vector3(pos.X, 1f, pos.Y),
			Quaternion.identity,
			Vector3.one);
	}

	private void HandleInput()
	{
		if (Input.GetKeyDown(KeyCode.RightArrow))
		{
			SelectNextVillager();
		}

		if (Input.GetKeyDown(KeyCode.LeftArrow))
		{
			SelectPreviousVillager();
		}

		if (selectedVillagerIndex == -1)
		{
			return;
		}

		if (selectedVillagerIndex >= villagerEntities.Count)
		{
			selectedVillagerIndex = 0;
		}

		uint villager =
			villagerEntities[selectedVillagerIndex];

		if (!simulation.Ecs.EntityExists(villager))
		{
			return;
		}

		if (Input.GetKeyDown(KeyCode.Alpha1))
		{
			simulation.AssignJob(villager, JobType.ChopWood);
			Log.LogMessage("Villager assigned to chop wood");
		}

		if (Input.GetKeyDown(KeyCode.Alpha2))
		{
			simulation.AssignJob(villager, JobType.Fish);
			Log.LogMessage("Villager assigned to fish");
		}

		if (Input.GetKeyDown(KeyCode.Alpha3))
		{
			simulation.AssignJob(villager, JobType.MineGold);
			Log.LogMessage("Villager assigned to mine gold");
		}

		if (Input.GetKeyDown(KeyCode.Alpha0))
		{
			simulation.AssignJob(villager, JobType.None);
			Log.LogMessage("Villager set to idle");
		}
	}

	private void OnGUI()
	{
		GUILayout.BeginArea(
			new Rect(10, 10, 250, 220),
			GUI.skin.box);

		GUILayout.Label("Controls");
		GUILayout.Label("TAB = Next Villager");
		GUILayout.Label("1 = Chop Wood");
		GUILayout.Label("2 = Fish");
		GUILayout.Label("3 = Mine Gold");
		GUILayout.Label("0 = Idle");

		GUILayout.Space(10);

		if (GUILayout.Button("Split Villagers Jobs"))
		{
			SplitVillagersJobs();
		}

		GUILayout.EndArea();

		DrawSelectedVillagerArrow();
		DrawSelectedVillagerInfo();
		DrawTownCenterInfo();
	}

	private void CacheVillagers()
	{
		villagerEntities.Clear();

		ConcurrentDictionary<uint, EntityTypeComponent> entities =
			simulation.Ecs.GetComponents<EntityTypeComponent>();

		foreach (KeyValuePair<uint, EntityTypeComponent> pair in entities)
		{
			if (pair.Value.EntityType != EntityType.Villager)
			{
				continue;
			}

			villagerEntities.Add(pair.Key);
		}

		if (villagerEntities.Count > 0)
		{
			selectedVillagerIndex = 0;
		}
	}

	private void CacheTownCenter()
	{
		ConcurrentDictionary<uint, EntityTypeComponent> entities =
			simulation.Ecs.GetComponents<EntityTypeComponent>();

		foreach (KeyValuePair<uint, EntityTypeComponent> pair in entities)
		{
			if (pair.Value.EntityType != EntityType.TownCenter)
			{
				continue;
			}

			townCenterEntity = pair.Key;
			return;
		}
	}

	private void SelectNextVillager()
	{
		if (villagerEntities.Count == 0)
		{
			selectedVillagerIndex = -1;
			return;
		}

		selectedVillagerIndex++;

		if (selectedVillagerIndex >= villagerEntities.Count)
		{
			selectedVillagerIndex = 0;
		}
	}
	
	private void SelectPreviousVillager()
	{
		if (villagerEntities.Count == 0)
		{
			selectedVillagerIndex = -1;
			return;
		}

		selectedVillagerIndex--;

		if (selectedVillagerIndex < 0)
		{
			selectedVillagerIndex = villagerEntities.Count - 1;
		}
	}

	private void DrawSelectedVillagerArrow()
	{
		if (selectedVillagerIndex == -1)
		{
			return;
		}

		if (selectedVillagerIndex >= villagerEntities.Count)
		{
			return;
		}

		uint villager =
			villagerEntities[selectedVillagerIndex];

		if (!simulation.Ecs.TryGetComponent(
			    villager,
			    out PositionComponent<CoordinateType> position))
		{
			return;
		}

		Vector3 worldPosition =
			new Vector3(
				position.Position.X,
				2.5f,
				position.Position.Y);

		Vector3 screenPosition =
			Camera.main.WorldToScreenPoint(worldPosition);

		if (screenPosition.z < 0f)
		{
			return;
		}

		float size = 40f;

		Rect rect =
			new Rect(
				screenPosition.x - size * 0.5f,
				Screen.height - screenPosition.y - size,
				size,
				size);

		GUIStyle style =
			new GUIStyle(GUI.skin.label);

		style.fontSize = 32;
		style.alignment = TextAnchor.MiddleCenter;

		GUI.Label(rect, "▼", style);
	}

	private void DrawSelectedVillagerInfo()
	{
		if (selectedVillagerIndex == -1)
		{
			return;
		}

		if (selectedVillagerIndex >= villagerEntities.Count)
		{
			return;
		}

		uint villager = villagerEntities[selectedVillagerIndex];

		if (!simulation.Ecs.TryGetComponent(villager, out InventoryComponent inventory))
		{
			return;
		}
		
		if (!simulation.Ecs.TryGetComponent(villager, out JobComponent job))
		{
			return;
		}

		if (!simulation.Ecs.TryGetComponent(villager, out FSMComponent fsm))
		{
			return;
		}

		GUILayout.BeginArea(new Rect(Screen.width - 220, 10, 200, 180), GUI.skin.box);

		GUILayout.Label($"Villager: {villager}");

		GUILayout.Space(5);

		GUILayout.Label($"State: {fsm.currentBehaviour}");
		GUILayout.Label($"job: {job.JobType}");
		GUILayout.Label($"Current job: {job.currentJobType}");
		GUILayout.Label($"Wood: {inventory.Wood}/{inventory.MaxWood}");
		GUILayout.Label($"Gold: {inventory.Gold}/{inventory.MaxGold}");
		GUILayout.Label($"Food: {inventory.Food}/{inventory.MaxFood}");

		GUILayout.EndArea();
	}

	private void DrawTownCenterInfo()
	{
		if (townCenterEntity == 0)
		{
			return;
		}

		if (!simulation.Ecs.TryGetComponent(
			    townCenterEntity,
			    out InventoryComponent inventory))
		{
			return;
		}

		GUILayout.BeginArea(
			new Rect(10, Screen.height - 120, 220, 100),
			GUI.skin.box);

		GUILayout.Label("Town Center");

		GUILayout.Space(5);

		GUILayout.Label($"Wood: {inventory.Wood}");
		GUILayout.Label($"Gold: {inventory.Gold}");
		GUILayout.Label($"Food: {inventory.Food}");

		GUILayout.EndArea();
	}

	private void SplitVillagersJobs()
	{
		if (villagerEntities.Count == 0)
		{
			return;
		}

		int totalVillagers =
			villagerEntities.Count;

		int woodCount =
			totalVillagers / 3;

		int fishCount =
			totalVillagers / 3;

		int goldCount =
			totalVillagers - woodCount - fishCount;

		int currentIndex = 0;

		for (int i = 0; i < woodCount; i++)
		{
			uint villager =
				villagerEntities[currentIndex];

			simulation.AssignJob(villager, JobType.ChopWood);

			currentIndex++;
		}

		for (int i = 0; i < fishCount; i++)
		{
			uint villager =
				villagerEntities[currentIndex];

			simulation.AssignJob(villager, JobType.Fish);

			currentIndex++;
		}

		for (int i = 0; i < goldCount; i++)
		{
			uint villager =
				villagerEntities[currentIndex];

			simulation.AssignJob(villager, JobType.MineGold);

			currentIndex++;
		}
	}

	private void BuildGridMatrices()
	{
		matricesByType.Clear();

		matricesByType[NodeType.Plain] =
			new List<Matrix4x4>();

		matricesByType[NodeType.Mountain] =
			new List<Matrix4x4>();

		matricesByType[NodeType.Sand] =
			new List<Matrix4x4>();

		matricesByType[NodeType.Lagoon] =
			new List<Matrix4x4>();

		GridGraphComponent graph =
			Graph;

		foreach (uint nodeEntity in graph.Nodes)
		{
			NodeCoordinateComponent<CoordinateType> coordinate =
				simulation.Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);

			NodeTypeComponent type =
				simulation.Ecs.GetComponent<NodeTypeComponent>(nodeEntity);

			Matrix4x4 matrix =
				Matrix4x4.TRS(
					new Vector3(
						coordinate.Coordinate.X,
						0f,
						coordinate.Coordinate.Y),
					Quaternion.identity,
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
		List<Matrix4x4> matrices =
			matricesByType[type];

		for (int i = 0; i < matrices.Count; i += batchSize)
		{
			int count =
				Mathf.Min(batchSize, matrices.Count - i);

			Graphics.DrawMeshInstanced(
				gridMesh,
				0,
				material,
				matrices.GetRange(i, count));
		}
	}
}