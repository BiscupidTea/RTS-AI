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

	private Simulation simulation;
	private EventBus eventBus;

	private readonly List<uint> selectedCategoryEntities = new List<uint>();
	private int selectedEntityIndex = -1;

	private EntityType currentSelectionCategory = EntityType.Villager;

	private uint townCenterEntity;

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
	
	public void SelectEntity(int index)
	{
		if (index < 0)
		{
			return;
		}

		if (index >= selectedCategoryEntities.Count)
		{
			return;
		}

		selectedEntityIndex = index;
	}

	public void ChangeCategory(EntityType type)
	{
		if (currentSelectionCategory == type)
		{
			return;
		}

		currentSelectionCategory = type;
		RebuildSelectionList();
	}

	public void SelectNextEntity()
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

	public void SelectPreviousEntity()
	{
		if (selectedCategoryEntities.Count == 0)
		{
			selectedEntityIndex = -1;
			return;
		}

		selectedEntityIndex--;

		if (selectedEntityIndex < 0)
		{
			selectedEntityIndex = selectedCategoryEntities.Count - 1;
		}
	}

	private void RebuildSelectionList()
	{
		selectedCategoryEntities.Clear();

		ConcurrentDictionary<uint, EntityTypeComponent> entities =
			simulation.Ecs.GetComponents<EntityTypeComponent>();

		foreach (KeyValuePair<uint, EntityTypeComponent> pair in entities)
		{
			if (pair.Value.EntityType != currentSelectionCategory)
			{
				continue;
			}

			selectedCategoryEntities.Add(pair.Key);
		}

		selectedEntityIndex = selectedCategoryEntities.Count > 0 ? 0 : -1;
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
			townCenterEntity = evt.EntityId;
		}
	}
}