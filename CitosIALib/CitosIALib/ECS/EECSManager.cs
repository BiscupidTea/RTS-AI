using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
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

		public ECSManager(int maxThreads)
		{
			parallelOptions = new ParallelOptions()
			{
				MaxDegreeOfParallelism = maxThreads
			};

			entities = new ConcurrentDictionary<uint, ECSEntity>();
			components = new ConcurrentDictionary<Type, object>();
			systems = new List<ECSSystem>();
		}

		public void Init()
		{
			// Systems
			foreach (Type type in typeof(ECSSystem).Assembly.GetTypes())
			{
				if (typeof(ECSSystem).IsAssignableFrom(type) && !type.IsAbstract)
				{
					ECSSystem system = Activator.CreateInstance(type) as ECSSystem;
					system.SetManager(this);
					systems.Add(system);
				}
			}

			for (int i = 0; i < systems.Count; i++)
			{
				systems[i].Initialize();
			}

			// Components
			foreach (Type type in typeof(ECSComponent).Assembly.GetTypes())
			{
				if (typeof(ECSComponent).IsAssignableFrom(type) && !type.IsAbstract)
				{
					Type dictType = typeof(ConcurrentDictionary<,>).MakeGenericType(typeof(uint), type);
					components[type] = Activator.CreateInstance(dictType);
				}
			}
		}

		public void Tick(float deltaTime)
		{
			Parallel.ForEach(systems, parallelOptions, system =>
			{
				system.PreExecute(deltaTime);
			});

			Parallel.ForEach(systems, parallelOptions, system =>
			{
				system.Execute(deltaTime);
			});

			Parallel.ForEach(systems, parallelOptions, system =>
			{
				system.PostExecute(deltaTime);
			});
		}

		public uint CreateEntity()
		{
			ECSEntity entity = new ECSEntity();
			entities.TryAdd(entity.GetID(), entity);
			return entity.GetID();
		}

		public void AddComponent<ComponentType>(uint entityID, ComponentType component)
			where ComponentType : ECSComponent
		{
			component.EntityOwnerID = entityID;

			ConcurrentDictionary<uint, ComponentType> dict =
				(ConcurrentDictionary<uint, ComponentType>)components[typeof(ComponentType)];

			dict[entityID] = component;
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
			where ComponentType : ECSComponent
		{
			return (ConcurrentDictionary<uint, ComponentType>)components[typeof(ComponentType)];
		}
	}
}