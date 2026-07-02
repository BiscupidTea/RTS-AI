using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib;
using CitosIALib.Base;
using CitosIALib.ECS.Components;
using CitosIALib.Events;
using CitosIALib.Map;
using CitosIALib.Tools;
using UnityEngine;

public class SimulationLogic : MonoBehaviour
{
	public Simulation Simulation => simulation;

	public IReadOnlyList<uint> SelectedCategoryEntities => selectedCategoryEntities;

	public int SelectedEntityIndex => selectedEntityIndex;

	public EntityType CurrentSelectionCategory => currentSelectionCategory;

	public uint SelectedEntity
	{
		get
		{
			if (selectedEntityIndex < 0)
			{
				return 0;
			}

			if (selectedEntityIndex >= selectedCategoryEntities.Count)
			{
				return 0;
			}

			return selectedCategoryEntities[selectedEntityIndex];
		}
	}

	private bool AlarmState = false;

	private Simulation simulation;
	private EventBus eventBus;

	private readonly List<uint> selectedCategoryEntities = new List<uint>();

	private int selectedEntityIndex = -1;

	private uint townCenterEntity;

	private EntityType currentSelectionCategory = EntityType.Villager;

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

	public void Init(Simulation newSimulation)
	{
		simulation = newSimulation;
		
		eventBus = ServiceProvider.Instance.GetService<EventBus>();
		eventBus.Subscribe<EntityDestroyedEvent>(OnEntityDestroyed);
		eventBus.Subscribe<ComponentAddedEvent<EntityTypeComponent>>(OnEntityTypeAdded);

		CacheTownCenter();

		RebuildSelectionList();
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
	}

	public void SetAlarm()
	{
		AlarmState = !AlarmState;
		simulation.SetAlarm(AlarmState);
	}
	
	private void HandleInput()
	{
		HandleCategorySelection();

		if (Input.GetKeyDown(KeyCode.RightArrow))
		{
			SelectNextEntity();
		}

		if (Input.GetKeyDown(KeyCode.LeftArrow))
		{
			SelectPreviousEntity();
		}

		HandleTowerPlacementInput();

		uint selectedEntity = SelectedEntity;

		if (selectedEntity == 0)
		{
			return;
		}

		if (!simulation.Ecs.EntityExists(selectedEntity))
		{
			RebuildSelectionList();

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

	private void HandleCategorySelection()
	{
		if (Input.GetKeyDown(KeyCode.F1))
		{
			ChangeCategory(EntityType.Villager);
		}

		if (Input.GetKeyDown(KeyCode.F2))
		{
			ChangeCategory(EntityType.Caravan);
		}

		if (Input.GetKeyDown(KeyCode.F3))
		{
			ChangeCategory(EntityType.Builder);
		}

		if (Input.GetKeyDown(KeyCode.F4))
		{
			ChangeCategory(EntityType.TownCenter);
		}
		
		if (Input.GetKeyDown(KeyCode.F5))
		{
			ChangeCategory(EntityType.Rabbit);
		}

		if (Input.GetKeyDown(KeyCode.F6))
		{
			ChangeCategory(EntityType.Lion);
		}
	}

	private void ChangeCategory(EntityType type)
	{
		if (currentSelectionCategory == type)
		{
			return;
		}

		currentSelectionCategory = type;

		RebuildSelectionList();
	}

	private void RebuildSelectionList()
	{
		selectedCategoryEntities.Clear();

		ConcurrentDictionary<uint, EntityTypeComponent> entities = simulation.Ecs.GetComponents<EntityTypeComponent>();

		foreach (KeyValuePair<uint, EntityTypeComponent> pair in entities)
		{
			if (pair.Value.EntityType != currentSelectionCategory)
			{
				continue;
			}

			selectedCategoryEntities.Add(pair.Key);
		}

		if (selectedCategoryEntities.Count > 0)
		{
			selectedEntityIndex = 0;
		}
		else
		{
			selectedEntityIndex = -1;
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
		ConcurrentDictionary<uint, EntityTypeComponent> entities = simulation.Ecs.GetComponents<EntityTypeComponent>();

		List<uint> villagers = new List<uint>();

		foreach (KeyValuePair<uint, EntityTypeComponent> pair in entities)
		{
			if (pair.Value.EntityType != EntityType.Villager)
			{
				continue;
			}

			villagers.Add(pair.Key);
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
			simulation.AssignJob(villagers[currentIndex], JobType.ChopWood);
			currentIndex++;
		}

		for (int i = 0; i < fishCount; i++)
		{
			simulation.AssignJob(villagers[currentIndex], JobType.Fish);
			currentIndex++;
		}

		for (int i = 0; i < goldCount; i++)
		{
			simulation.AssignJob(villagers[currentIndex], JobType.MineGold);
			currentIndex++;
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
		if (selectedCategoryEntities.Count == 0)
		{
			selectedEntityIndex = -1;

			return;
		}

		selectedEntityIndex++;

		if (selectedEntityIndex >= selectedCategoryEntities.Count)
		{
			selectedEntityIndex = 0;
		}
	}

	private void SelectPreviousEntity()
	{
		if (selectedCategoryEntities.Count == 0)
		{
			selectedEntityIndex = -1;

			return;
		}

		selectedEntityIndex--;

		if (selectedEntityIndex < 0)
		{
			selectedEntityIndex =
				selectedCategoryEntities.Count - 1;
		}
	}
	
	private void OnEntityDestroyed(in EntityDestroyedEvent evt)
	{
		selectedCategoryEntities.Remove(evt.EntityId);
		if (townCenterEntity == evt.EntityId)
		{
			townCenterEntity = 0;
		}

		if (SelectedEntity == 0)
		{
			RebuildSelectionList();
		}
	}

	private void OnEntityTypeAdded(in ComponentAddedEvent<EntityTypeComponent> evt)
	{
		EntityType type = evt.Component.EntityType;
		if (type == currentSelectionCategory)
		{
			selectedCategoryEntities.Add(evt.EntityId);

			if (selectedEntityIndex == -1)
			{
				selectedEntityIndex = 0;
			}
		}

		if (type == EntityType.TownCenter)
		{
			townCenterEntity =
				evt.EntityId;
		}
	}
}