using System;
using System.Collections.Concurrent;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class VoronoiSystem<NodeT, CoordType> : ECSSystem
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private IGraph<NodeT> graph;

		private ConcurrentDictionary<uint, VoronoiComponent> voronoiComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;

		private Voronoi<NodeT, CoordType> voronoi;

		public override void Initialize()
		{
			graph = ServiceProvider.Instance.GetService<IGraph<NodeT>>();
			voronoi = new Voronoi<NodeT, CoordType>();
		}

		public override void PreExecute(float deltaTime)
		{
			voronoiComponents = EcsManager.GetComponents<VoronoiComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
		}

		public override void Execute(float deltaTime)
		{

		}

		public override void PostExecute(float deltaTime)
		{
			voronoiComponents = null;
			movementComponents = null;
		}
	}
}