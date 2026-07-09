using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Events;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS
{
	public class ECSManager : IService, IDisposable
	{
		public bool IsPersistance => false;

		private readonly ParallelOptions parallelOptions;

		private uint nextEntityId;

		private readonly List<uint> entityIds;
		private readonly ConcurrentDictionary<uint, List<Type>> entityComponents;

		private readonly ConcurrentDictionary<Type, object> components;
		private readonly ConcurrentDictionary<Type, List<uint>> componentEntities;

		private readonly ConcurrentDictionary<Type, (bool IsActive, ECSSystem System)> systems;

		private readonly EventBus eventBus;
		private readonly ConcurrentQueue<uint> pendingEntitiesToDestroy;


		public ECSManager(int maxThreads)
		{
			parallelOptions = new ParallelOptions()
			{
				MaxDegreeOfParallelism = maxThreads
			};

			entityIds = new List<uint>();
			entityComponents = new ConcurrentDictionary<uint, List<Type>>();
			components = new ConcurrentDictionary<Type, object>();
			componentEntities = new ConcurrentDictionary<Type, List<uint>>();

			systems = new ConcurrentDictionary<Type, (bool, ECSSystem)>();

			pendingEntitiesToDestroy = new ConcurrentQueue<uint>();
			eventBus = ServiceProvider.Instance.GetService<EventBus>();
		}

		public void Init()
		{
			foreach ((bool IsActive, ECSSystem System) system in systems.Values)
			{
				system.System.Initialize();
			}
		}

		public void Dispose()
		{
			foreach ((bool IsActive, ECSSystem System) system in systems.Values)
			{
				system.System.Dispose();
			}
		}

		public void Tick(float deltaTime)
		{
			Parallel.ForEach(systems.Values, parallelOptions, system =>
			{
				if (system.IsActive)
				{
					system.System.PreExecute(deltaTime);
				}
			});

			Parallel.ForEach(systems.Values, parallelOptions, system =>
			{
				if (system.IsActive)
				{
					system.System.Execute(deltaTime);
				}
			});

			Parallel.ForEach(systems.Values, parallelOptions, system =>
			{
				if (system.IsActive)
				{
					system.System.PostExecute(deltaTime);
				}
			});

			ProcessPendingDestroy();
		}

		private void ProcessPendingDestroy()
		{
			while (pendingEntitiesToDestroy.TryDequeue(out uint entityId))
			{
				if (!entityComponents.TryGetValue(entityId, out List<Type> componentTypes))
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

				for (int i = componentTypes.Count - 1; i >= 0; i--)
				{
					Type componentType = componentTypes[i];

					if (!components.TryGetValue(componentType, out object value))
					{
						continue;
					}

					value.GetType().GetMethod("TryRemove").Invoke(value, new object[] { entityId, null });

					if (componentEntities.TryGetValue(componentType, out List<uint> entities))
					{
						entities.Remove(entityId);
					}
				}

				entityComponents.Remove(entityId, out _);
				entityIds.Remove(entityId);
			}
		}

		public uint CreateEntity()
		{
			uint entityId = nextEntityId++;
			entityIds.Add(entityId);
			eventBus.Raise<EntityCreatedEvent>(entityId);
			return entityId;
		}

		public void RegisterSystem(ECSSystem system, bool isActive)
		{
			Type systemType = system.GetType();
			systems.TryAdd(systemType, (isActive, system));
		}

		public void SetSystem<SystemType>(bool state) where SystemType : ECSSystem
		{
			Type systemType = typeof(SystemType);

			if (!systems.TryGetValue(systemType, out (bool IsActive, ECSSystem System) system))
			{
				return;
			}

			systems[systemType] = (state, system.System);
		}

		public void AddComponent<ComponentType>(uint entityID, ComponentType component) where ComponentType : ECSComponent
		{
			Type type = typeof(ComponentType);

			ConcurrentDictionary<uint, ComponentType> dictionary =
				(ConcurrentDictionary<uint, ComponentType>)components.GetOrAdd(type, t => new ConcurrentDictionary<uint, ComponentType>());

			dictionary[entityID] = component;

			if (!componentEntities.TryGetValue(type, out List<uint> entities))
			{
				entities = new List<uint>();
				componentEntities[type] = entities;
			}

			entities.Add(entityID);

			if (!entityComponents.TryGetValue(entityID, out List<Type> componentTypes))
			{
				componentTypes = new List<Type>();
				entityComponents[entityID] = componentTypes;
			}

			componentTypes.Add(type);
			eventBus.Raise<ComponentAddedEvent<ComponentType>>(entityID, component);
		}

		public bool RemoveComponent<ComponentType>(uint entityId) where ComponentType : ECSComponent
		{
			Type type = typeof(ComponentType);

			if (!components.TryGetValue(type, out object value))
			{
				return false;
			}

			ConcurrentDictionary<uint, ComponentType> dictionary = (ConcurrentDictionary<uint, ComponentType>)value;

			bool removed = dictionary.TryRemove(entityId, out _);

			if (!removed)
			{
				return false;
			}

			if (componentEntities.TryGetValue(type, out List<uint> entities))
			{
				entities.Remove(entityId);
			}

			if (entityComponents.TryGetValue(entityId, out List<Type> componentTypes))
			{
				componentTypes.Remove(type);
			}

			return true;
		}

		public bool HasComponent<ComponentType>(uint entityId) where ComponentType : ECSComponent
		{
			if (!components.TryGetValue(typeof(ComponentType), out object value))
			{
				return false;
			}

			ConcurrentDictionary<uint, ComponentType> dictionary = (ConcurrentDictionary<uint, ComponentType>)value;
			return dictionary.ContainsKey(entityId);
		}

		public ComponentType GetComponent<ComponentType>(uint entityID) where ComponentType : ECSComponent
		{
			ConcurrentDictionary<uint, ComponentType> dictionary = (ConcurrentDictionary<uint, ComponentType>)components[typeof(ComponentType)];
			return dictionary[entityID];
		}

		public bool TryGetComponent<ComponentType>(uint entityId, out ComponentType component) where ComponentType : ECSComponent
		{
			component = default;

			if (!components.TryGetValue(typeof(ComponentType), out object value))
			{
				return false;
			}

			ConcurrentDictionary<uint, ComponentType> dictionary =
				(ConcurrentDictionary<uint, ComponentType>)value;

			return dictionary.TryGetValue(entityId, out component);
		}


		public ConcurrentDictionary<uint, ComponentType> GetComponents<ComponentType>() where ComponentType : ECSComponent
		{
			Type type = typeof(ComponentType);
			return (ConcurrentDictionary<uint, ComponentType>)components.GetOrAdd(type, t => new ConcurrentDictionary<uint, ComponentType>());
		}

		public bool EntityExists(uint entityId)
		{
			return entityIds.Contains(entityId);
		}

		public IEnumerable<uint> GetEntitiesWithComponents(params Type[] componentTypes)
		{
			if (componentTypes == null || componentTypes.Length == 0)
			{
				return Array.Empty<uint>();
			}

			List<IEnumerable<uint>> collections = new List<IEnumerable<uint>>();

			foreach (Type componentType in componentTypes)
			{
				if (!componentEntities.TryGetValue(componentType, out List<uint> entities))
				{
					return Array.Empty<uint>();
				}

				collections.Add(entities);
			}

			return GetCommonElements(collections.ToArray());
		}
		
		public IEnumerable<uint> GetEntitiesWithoutComponent<ComponentType>() where ComponentType : ECSComponent
		{
			Type type = typeof(ComponentType);

			foreach (uint entityId in entityIds)
			{
				if (!HasComponent<ComponentType>(entityId))
				{
					yield return entityId;
				}
			}
		}

		private IEnumerable<T> GetCommonElements<T>(params IEnumerable<T>[] collections)
		{
			if (collections == null || collections.Length == 0)
				return new HashSet<T>();

			HashSet<T> result = new HashSet<T>(collections[0]);

			for (int i = 1; i < collections.Length; i++)
			{
				result.IntersectWith(collections[i]);
			}

			return result;
		}
	}
}