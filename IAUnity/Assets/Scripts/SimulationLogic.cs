using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib;
using CitosIALib.ECS.Components;
using CitosIALib.Events;
using CitosIALib.Map;
using CitosIALib.Tools;
using UnityEngine;

public class SimulationLogic : MonoBehaviour
{
	public Simulation Simulation => simulation;
	public IReadOnlyList<uint> SelectableEntities => selectableEntities;
	public int SelectedEntityIndex => selectedEntityIndex;
	public uint TownCenterEntity => townCenterEntity;

	[SerializeField]
	private int seed;

	private Simulation simulation;
	private EventBus eventBus;

	private readonly List<uint> selectableEntities = new List<uint>();
	private int selectedEntityIndex = -1;
	private uint townCenterEntity;
	
	public bool IsCreatingTower
	{
		get;
		private set;
	}

	public CoordinateType CurrentTowerPreviewPosition
	{
		get;
		private set;
	}

	public void ToggleTowerPlacement()
	{
		IsCreatingTower = !IsCreatingTower;
	}

	public void Init()
	{
		simulation = new Simulation(seed);

		simulation.Init();

		eventBus = ServiceProvider.Instance.GetService<EventBus>();
		eventBus.Subscribe<EntityDestroyedEvent>(OnEntityDestroyed);
		eventBus.Subscribe<ComponentAddedEvent<EntityTypeComponent>>(OnEntityTypeAdded);

		CacheSelectableEntities();
		CacheTownCenter();
	}

	public void Tick(float deltaTime)
	{
		HandleInput();
		simulation.Update(deltaTime);
	}

	public void Dispose()
	{
		if (eventBus != null)
		{
			eventBus.Unsubscribe<EntityDestroyedEvent>(OnEntityDestroyed);
			eventBus.Unsubscribe<ComponentAddedEvent<EntityTypeComponent>>(OnEntityTypeAdded);
		}

		simulation.Dispose();
	}

	private void HandleInput()
	{
		if (Input.GetKeyDown(KeyCode.RightArrow))
		{
			SelectNextEntity();
		}

		if (Input.GetKeyDown(KeyCode.LeftArrow))
		{
			SelectPreviousEntity();
		}
		
		HandleTowerPlacementInput();

		if (selectedEntityIndex == -1)
		{
			return;
		}

		if (selectedEntityIndex >= selectableEntities.Count)
		{
			selectedEntityIndex = 0;
		}

		uint selectedEntity = selectableEntities[selectedEntityIndex];
		
		if (!simulation.Ecs.EntityExists(selectedEntity))
		{
			return;
		}

		if (!simulation.Ecs.TryGetComponent(selectedEntity, out EntityTypeComponent entityType))
		{
			return;
		}

		if (entityType.EntityType != EntityType.Villager)
		{
			return;
		}

		if (Input.GetKeyDown(KeyCode.Alpha1))
		{
			simulation.AssignJob(selectedEntity, JobType.ChopWood);
			Log.LogMessage("Villager assigned to chop wood");
		}

		if (Input.GetKeyDown(KeyCode.Alpha2))
		{
			simulation.AssignJob(selectedEntity, JobType.Fish);
			Log.LogMessage("Villager assigned to fish");
		}

		if (Input.GetKeyDown(KeyCode.Alpha3))
		{
			simulation.AssignJob(selectedEntity, JobType.MineGold);
			Log.LogMessage("Villager assigned to mine gold");
		}

		if (Input.GetKeyDown(KeyCode.Alpha0))
		{
			simulation.AssignJob(selectedEntity, JobType.None);
			Log.LogMessage("Villager set to idle");
		}
	}
	
	private void HandleTowerPlacementInput()
	{
		if (!IsCreatingTower)
		{
			return;
		}

		Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

		if (!Physics.Raycast(ray, out RaycastHit hit))
		{
			return;
		}

		int x = Mathf.RoundToInt(hit.point.x);
		int y = Mathf.RoundToInt(hit.point.z);
		CoordinateType preview = new CoordinateType();

		preview.Set(x, y);
		CurrentTowerPreviewPosition = preview;

		if (!Input.GetMouseButtonDown(0))
		{
			return;
		}

		if (simulation.TryCreateConstructionSite(x, y))
		{
			IsCreatingTower = false;
		}
	}

	public void SplitVillagersJobs()
	{
		List<uint> villagers = new List<uint>();

		foreach (uint entity in selectableEntities)
		{
			if (!simulation.Ecs.TryGetComponent(entity, out EntityTypeComponent type))
			{
				continue;
			}

			if (type.EntityType != EntityType.Villager)
			{
				continue;
			}

			villagers.Add(entity);
		}

		if (villagers.Count == 0)
		{
			return;
		}

		int totalVillagers = villagers.Count;
		int woodCount = totalVillagers / 3;
		int fishCount = totalVillagers / 3;
		int goldCount = totalVillagers - woodCount - fishCount;
		int currentIndex = 0;

		for (int i = 0; i < woodCount; i++)
		{
			uint villager = villagers[currentIndex];
			simulation.AssignJob(villager, JobType.ChopWood);
			currentIndex++;
		}

		for (int i = 0; i < fishCount; i++)
		{
			uint villager = villagers[currentIndex];
			simulation.AssignJob(villager, JobType.Fish);
			currentIndex++;
		}

		for (int i = 0; i < goldCount; i++)
		{
			uint villager = villagers[currentIndex];
			simulation.AssignJob(villager, JobType.MineGold);
			currentIndex++;
		}
	}

	private void CacheSelectableEntities()
	{
		selectableEntities.Clear();
		ConcurrentDictionary<uint, EntityTypeComponent> entities = simulation.Ecs.GetComponents<EntityTypeComponent>();

		foreach (KeyValuePair<uint, EntityTypeComponent> pair in entities)
		{
			EntityType type = pair.Value.EntityType;

			if (type != EntityType.Villager && type != EntityType.Builder && type != EntityType.Caravan)
			{
				continue;
			}
			selectableEntities.Add(pair.Key);
		}

		if (selectableEntities.Count > 0)
		{
			selectedEntityIndex = 0;
		}
		else
		{
			selectedEntityIndex = -1;
		}
	}

	private void CacheTownCenter()
	{
		ConcurrentDictionary<uint, EntityTypeComponent> entities = simulation.Ecs.GetComponents<EntityTypeComponent>();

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

	private void SelectNextEntity()
	{
		if (selectableEntities.Count == 0)
		{
			selectedEntityIndex = -1;

			return;
		}

		selectedEntityIndex++;

		if (selectedEntityIndex >= selectableEntities.Count)
		{
			selectedEntityIndex = 0;
		}
	}

	private void SelectPreviousEntity()
	{
		if (selectableEntities.Count == 0)
		{
			selectedEntityIndex = -1;

			return;
		}

		selectedEntityIndex--;

		if (selectedEntityIndex < 0)
		{
			selectedEntityIndex = selectableEntities.Count - 1;
		}
	}

	private void OnEntityDestroyed(in EntityDestroyedEvent evt)
	{
		selectableEntities.Remove(evt.EntityId);

		if (townCenterEntity == evt.EntityId)
		{
			townCenterEntity = 0;
		}
	}

	private void OnEntityTypeAdded(in ComponentAddedEvent<EntityTypeComponent> evt)
	{
		EntityType type = evt.Component.EntityType;

		if (type == EntityType.Villager ||
		    type == EntityType.Builder ||
		    type == EntityType.Caravan)
		{
			selectableEntities.Add(evt.EntityId);

			if (selectedEntityIndex == -1)
			{
				selectedEntityIndex = 0;
			}
		}

		if (type == EntityType.TownCenter)
		{
			townCenterEntity = evt.EntityId;
		}
	}
}