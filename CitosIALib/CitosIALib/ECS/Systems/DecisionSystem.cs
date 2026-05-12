using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class DecisionSystem<NodeT, CoordType> : ECSSystem
		where NodeT : INode<CoordType, NodeT>
		where CoordType : System.IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private IGraph<NodeT> graph => ServiceProvider.Instance.GetService<IGraph<NodeT>>();

		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, HungerComponent> hungerComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, VoronoiComponent> voronoiComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			hungerComponents = EcsManager.GetComponents<HungerComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			voronoiComponents = EcsManager.GetComponents<VoronoiComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, EntityTypeComponent> pair in entityTypeComponents)
			{
				uint entity = pair.Key;
				
			}
		}

		public override void PostExecute(float deltaTime)
		{
			entityTypeComponents = null;
			fsmComponents = null;
			jobComponents = null;
			hungerComponents = null;
			inventoryComponents = null;
			movementComponents = null;
			voronoiComponents = null;
		}
	}
}