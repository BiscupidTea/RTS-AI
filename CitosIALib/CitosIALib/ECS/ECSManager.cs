using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Events;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS
{
	public class ECSManager : IService
	{
		public bool IsPersistance => false;

		private readonly ParallelOptions parallelOptions;

		private readonly ConcurrentDictionary<uint, ECSEntity> entities;
		private readonly ConcurrentDictionary<Type, object> components;
		private readonly List<ECSSystem> systems;

		private readonly EventBus eventBus;

		private readonly ConcurrentQueue<uint> pendingDestroy;

		public ECSManager(int maxThreads)
		{
			parallelOptions = new ParallelOptions()
			{
				MaxDegreeOfParallelism = maxThreads
			};

			entities = new ConcurrentDictionary<uint, ECSEntity>();
			components = new ConcurrentDictionary<Type, object>();
			systems = new List<ECSSystem>();

			pendingDestroy = new ConcurrentQueue<uint>();
			eventBus = ServiceProvider.Instance.GetService<EventBus>();
		}

		public void Init()
		{
			for (int i = 0; i < systems.Count; i++)
			{
				systems[i].Initialize();
			}
		}

		public void RegisterSystem(ECSSystem system)
		{
			systems.Add(system);
		}

		public void Tick(float deltaTime)
		{
			Parallel.ForEach(systems, parallelOptions, system => { system.PreExecute(deltaTime); });

			Parallel.ForEach(systems, parallelOptions, system => { system.Execute(deltaTime); });

			Parallel.ForEach(systems, parallelOptions, system => { system.PostExecute(deltaTime); });

			ProcessPendingDestroy();
		}

		public uint CreateEntity()
		{
			ECSEntity entity = new ECSEntity();

			entities.TryAdd(entity.GetID(), entity);

			eventBus.Raise<EntityCreatedEvent>(entity.GetID());

			return entity.GetID();
		}

		public bool EntityExists(uint entityId)
		{
			return entities.ContainsKey(entityId);
		}

		public void DestroyEntity(uint entityId)
		{
			pendingDestroy.Enqueue(entityId);
		}

		private void ProcessPendingDestroy()
		{
			while (pendingDestroy.TryDequeue(out uint entityId))
			{
				if (!entities.TryRemove(entityId, out _))
				{
					continue;
				}

				EntityType entityType = EntityType.None;

				if (TryGetComponent(entityId, out EntityTypeComponent type))
				{
					entityType = type.EntityType;
				}

				CoordinateType position = new CoordinateType();

				if (TryGetComponent(entityId, out PositionComponent<CoordinateType> pos))
				{
					position = pos.Position;
				}

				Log.LogMessage($"Entity destroyed: {entityId} = {entityType}");

				eventBus.Raise<EntityDestroyedEvent>(entityId, entityType, position);
				
				foreach (KeyValuePair<Type, object> pair in components)
				{
					IDictionary dictionary = (IDictionary)pair.Value;
					dictionary.Remove(entityId);
				}
			}
		}

		public void AddComponent<ComponentType>(uint entityID, ComponentType component)
			where ComponentType : ECSComponent
		{
			Type type = typeof(ComponentType);

			object dictObj = components.GetOrAdd(
				type,
				t => new ConcurrentDictionary<uint, ComponentType>());

			ConcurrentDictionary<uint, ComponentType> dict =
				(ConcurrentDictionary<uint, ComponentType>)dictObj;

			component.EntityOwnerID = entityID;

			dict[entityID] = component;

			eventBus.Raise<ComponentAddedEvent<ComponentType>>(entityID, component);
		}

		public bool HasComponent<ComponentType>(uint entityID)
			where ComponentType : ECSComponent
		{
			ConcurrentDictionary<uint, ComponentType> dict =
				(ConcurrentDictionary<uint, ComponentType>)components[typeof(ComponentType)];

			return dict.ContainsKey(entityID);
		}

		public ComponentType GetComponent<ComponentType>(uint entityID)
			where ComponentType : ECSComponent
		{
			ConcurrentDictionary<uint, ComponentType> dict =
				(ConcurrentDictionary<uint, ComponentType>)components[typeof(ComponentType)];

			return dict[entityID];
		}

		public ConcurrentDictionary<uint, ComponentType> GetComponents<ComponentType>()
		{
			Type type = typeof(ComponentType);

			if (!components.TryGetValue(type, out object componentDict))
			{
				ConcurrentDictionary<uint, ComponentType> newDictionary =
					new ConcurrentDictionary<uint, ComponentType>();

				components[type] = newDictionary;

				return newDictionary;
			}

			return (ConcurrentDictionary<uint, ComponentType>)componentDict;
		}

		public bool TryGetComponent<ComponentType>(uint entityID, out ComponentType component)
			where ComponentType : ECSComponent
		{
			Type type = typeof(ComponentType);

			if (!components.TryGetValue(type, out object dictObj))
			{
				component = null;
				return false;
			}

			ConcurrentDictionary<uint, ComponentType> dict =
				(ConcurrentDictionary<uint, ComponentType>)dictObj;

			if (!dict.TryGetValue(entityID, out component))
			{
				return false;
			}

			return true;
		}

		public List<uint> GetEntitiesByType(EntityType entityType)
		{
			List<uint> entitiesFound = new List<uint>();

			if (!components.TryGetValue(
				    typeof(EntityTypeComponent),
				    out object dictObj))
			{
				return entitiesFound;
			}

			ConcurrentDictionary<uint, EntityTypeComponent> dict =
				(ConcurrentDictionary<uint, EntityTypeComponent>)dictObj;

			foreach (KeyValuePair<uint, EntityTypeComponent> pair in dict)
			{
				if (pair.Value.EntityType == entityType)
				{
					entitiesFound.Add(pair.Key);
				}
			}

			return entitiesFound;
		}
	}
}