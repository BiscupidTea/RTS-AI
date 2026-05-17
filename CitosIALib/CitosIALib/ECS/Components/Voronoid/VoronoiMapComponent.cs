using System.Collections.Generic;
using CitosIALib.Pathfinding;

namespace CitosIALib.ECS.Components
{
	public class VoronoiMapComponent : ECSComponent
	{
		public VoronoiKey Key;
		public uint[] Owners;
		
		public int[] Costs;
		public bool IsDirty;
		
		public HashSet<uint> DirtySeeds = new HashSet<uint>();
	}
}