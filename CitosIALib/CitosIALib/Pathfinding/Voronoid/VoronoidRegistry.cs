using System;
using System.Collections.Generic;
using CitosIALib.Tools;

namespace CitosIALib.Pathfinding
{
	public sealed class VoronoiRegistry<NodeT, CoordType> : IService
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		public bool IsPersistance => false;

		private readonly Dictionary<VoronoiKey, Voronoi<NodeT, CoordType>> voronois;

		public VoronoiRegistry()
		{
			voronois = new Dictionary<VoronoiKey, Voronoi<NodeT, CoordType>>();
		}

		public bool TryGetVoronoi(VoronoiKey key, out Voronoi<NodeT, CoordType> voronoi)
		{
			return voronois.TryGetValue(key, out voronoi);
		}

		public void RegisterVoronoi(VoronoiKey key, Voronoi<NodeT, CoordType> voronoi)
		{
			voronois[key] = voronoi;
		}

		public void RemoveVoronoi(VoronoiKey key)
		{
			voronois.Remove(key);
		}
	}
}