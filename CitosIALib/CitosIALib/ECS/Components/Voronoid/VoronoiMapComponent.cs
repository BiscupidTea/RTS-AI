using System;
using CitosIALib.Pathfinding;

namespace CitosIALib.ECS.Components
{
	public sealed class VoronoiMapComponent : ECSComponent
	{
		public VoronoiKey Key;
		
		public bool IsDirty;
		
		public uint[] Owners;
		public int[] Costs;
	}
}