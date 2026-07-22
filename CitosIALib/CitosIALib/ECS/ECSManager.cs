using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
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

		private readonly List<uint> entities;
		private readonly ConcurrentDictionary<Type, object> components;
		private readonly ConcurrentDictionary<Type, HashSet<uint>> componentEntities;

		private readonly ConcurrentDictionary<Type, (bool IsActive, ECSSystem System)> systems;

		private readonly EventBus eventBus;

		private readonly ConcurrentQueue<uint> pendingDestroy;
		private readonly ECSDiagnostics diagnostics;

		public ECSManager(int maxThreads, ECSDiagnostics diagnostics = null)
		{
			this.diagnostics = diagnostics;

			parallelOptions = new ParallelOptions()
			{
				MaxDegreeOfParallelism = maxThreads
			};

			nextEntityId = 0;

			entities = new List<uint>();

			components = new ConcurrentDictionary<Type, object>();
			componentEntities = new ConcurrentDictionary<Type, HashSet<uint>>();

			systems = new ConcurrentDictionary<Type, (bool, ECSSystem)>();

			pendingDestroy = new ConcurrentQueue<uint>();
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

		public void RegisterSystem(ECSSystem system, bool isActive)
		{
			Type systemType = system.GetType();
			systems.TryAdd(systemType, (isActive, system));
		}

		public void SetSystem<SystemType>(bool state)
			where SystemType : ECSSystem
		{
			Type systemType = typeof(SystemType);

			if (!systems.TryGetValue(systemType, out (bool IsActive, ECSSystem System) system))
			{
				return;
			}

			systems[systemType] = (state, system.System);
		}

		public bool IsSystemActive<SystemType>()
			where SystemType : ECSSystem
		{
			if (!systems.TryGetValue(typeof(SystemType), out (bool IsActive, ECSSystem System) system))
			{
				return false;
			}

			return system.IsActive;
		}

		public void Tick(float deltaTime)
		{
			diagnostics?.BeginFrame();
			diagnostics?.StartFrame();

			Parallel.ForEach(systems.Values, parallelOptions, system =>
			{
				if (!system.IsActive)
				{
					return;
				}

				ExecuteSystem(system.System, "PreExecute", () => system.System.PreExecute(deltaTime));
			});

			Parallel.ForEach(systems.Values, parallelOptions, system =>
			{
				if (!system.IsActive)
				{
					return;
				}

				ExecuteSystem(system.System, "Execute", () => system.System.Execute(deltaTime));
			});

			Parallel.ForEach(systems.Values, parallelOptions, system =>
			{
				if (!system.IsActive)
				{
					return;
				}

				ExecuteSystem(system.System, "PostExecute", () => system.System.PostExecute(deltaTime));
			});

			ProcessPendingDestroy();
			diagnostics?.EndFrame();
		}

		private void ExecuteSystem(ECSSystem system, string phase, Action action)
		{
			if (diagnostics != null)
			{
				diagnostics.ProfileSystem(system.GetType().Name, phase, action);
			}
			else
			{
				action();
			}
		}

		public uint CreateEntity()
		{
			uint entityId = nextEntityId++;
			entities.Add(entityId);
			eventBus.Raise<EntityCreatedEvent>(entityId);
			return entityId;
		}

		public bool EntityExists(uint entityId)
		{
			return entities.Contains(entityId);
		}

		public void DestroyEntity(uint entityId)
		{
			pendingDestroy.Enqueue(entityId);
		}

		private void ProcessPendingDestroy()
		{
			while (pendingDestroy.TryDequeue(out uint entityId))
			{
				if (!entities.Remove(entityId))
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

				//Log.LogMessage($"Entity destroyed: {entityId} = {entityType}");

				eventBus.Raise<EntityDestroyedEvent>(entityId, entityType, position);

				foreach (KeyValuePair<Type, object> pair in components)
				{
					if (componentEntities.TryGetValue(pair.Key, out HashSet<uint> entitySet))
					{
						lock (entitySet)
						{
							entitySet.Remove(entityId);
						}
					}

					IDictionary dictionary = (IDictionary)pair.Value;
					dictionary.Remove(entityId);
				}
			}
		}


		public void AddComponent<ComponentType>(uint entityID, ComponentType component)
			where ComponentType : ECSComponent
		{
			Type type = typeof(ComponentType);
			object dictObj = components.GetOrAdd(type, t => new ConcurrentDictionary<uint, ComponentType>());
			ConcurrentDictionary<uint, ComponentType> dict = (ConcurrentDictionary<uint, ComponentType>)dictObj;
			component.EntityOwnerID = entityID;
			dict[entityID] = component;

			HashSet<uint> entitySet = componentEntities.GetOrAdd(type, _ => new HashSet<uint>());

			lock (entitySet)
			{
				entitySet.Add(entityID);
			}

			eventBus.Raise<ComponentAddedEvent<ComponentType>>(entityID, component);
		}

		public void RemoveComponent<ComponentType>(uint entityID)
			where ComponentType : ECSComponent
		{
			Type type = typeof(ComponentType);

			if (!components.TryGetValue(type, out object dictObj))
			{
				return;
			}

			ConcurrentDictionary<uint, ComponentType> dict = (ConcurrentDictionary<uint, ComponentType>)dictObj;

			dict.TryRemove(entityID, out _);

			if (componentEntities.TryGetValue(type, out HashSet<uint> entitySet))
			{
				lock (entitySet)
				{
					entitySet.Remove(entityID);
				}
			}

			dict.TryRemove(entityID, out _);
		}

		public bool HasComponent<ComponentType>(uint entityID)
			where ComponentType : ECSComponent
		{
			ConcurrentDictionary<uint, ComponentType> dict = (ConcurrentDictionary<uint, ComponentType>)components[typeof(ComponentType)];
			return dict.ContainsKey(entityID);
		}

		public ComponentType GetComponent<ComponentType>(uint entityID)
			where ComponentType : ECSComponent
		{
			ConcurrentDictionary<uint, ComponentType> dict = (ConcurrentDictionary<uint, ComponentType>)components[typeof(ComponentType)];
			return dict[entityID];
		}

		public ConcurrentDictionary<uint, ComponentType> GetComponents<ComponentType>()
		{
			Type type = typeof(ComponentType);

			if (!components.TryGetValue(type, out object componentDict))
			{
				ConcurrentDictionary<uint, ComponentType> newDictionary = new ConcurrentDictionary<uint, ComponentType>();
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

			ConcurrentDictionary<uint, ComponentType> dict = (ConcurrentDictionary<uint, ComponentType>)dictObj;
			if (!dict.TryGetValue(entityID, out component))
			{
				return false;
			}

			return true;
		}

		public List<uint> GetEntitiesByType(EntityType entityType)
		{
			List<uint> entitiesFound = new List<uint>();

			if (!components.TryGetValue(typeof(EntityTypeComponent), out object dictObj))
			{
				return entitiesFound;
			}

			ConcurrentDictionary<uint, EntityTypeComponent> dict = (ConcurrentDictionary<uint, EntityTypeComponent>)dictObj;

			foreach (KeyValuePair<uint, EntityTypeComponent> pair in dict)
			{
				if (pair.Value.EntityType == entityType)
				{
					entitiesFound.Add(pair.Key);
				}
			}

			return entitiesFound;
		}

		public void DestroyNonPersistentEntities()
		{
			List<uint> entitiesToDestroy = new List<uint>();

			foreach (uint entityId in entities)
			{
				if (HasComponent<PersistentComponent>(entityId))
				{
					continue;
				}

				entitiesToDestroy.Add(entityId);
			}

			for (int i = 0; i < entitiesToDestroy.Count; i++)
			{
				DestroyEntity(entitiesToDestroy[i]);
			}
		}

		public IEnumerable<uint> GetEntitiesWithComponents(params Type[] componentTypes)
		{
			if (componentTypes == null || componentTypes.Length == 0)
			{
				return Array.Empty<uint>();
			}

			List<HashSet<uint>> collections = new List<HashSet<uint>>();

			foreach (Type componentType in componentTypes)
			{
				if (!componentEntities.TryGetValue(componentType, out HashSet<uint> entities))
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

			foreach (uint entityId in entities)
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