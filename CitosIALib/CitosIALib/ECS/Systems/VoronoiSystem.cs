using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class VoronoiSystem<NodeType, CoordType> : ECSSystem
		where NodeType : INode<CoordType>
		where CoordType : System.IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		private IGraph<NodeType> graph;

		private ConcurrentDictionary<uint, VoronoiComponent> voronoiComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;

		private Voronoi<NodeType, CoordType> voronoi;

		public override void Initialize()
		{
			graph = ServiceProvider.Instance.GetService<IGraph<NodeType>>();
			voronoi = new Voronoi<NodeType, CoordType>();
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