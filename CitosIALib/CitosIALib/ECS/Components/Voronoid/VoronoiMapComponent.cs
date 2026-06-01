using System.Collections.Generic;
using CitosIALib.Pathfinding;

namespace CitosIALib.ECS.Components
{
	public sealed class VoronoiMapComponent : ECSComponent
	{
		public VoronoiKey Key;
		
		public bool IsDirty;
		
		public uint[] Owners;
		public int[] Costs;
		
		public HashSet<uint> DirtySeeds = new HashSet<uint>();
	}
}