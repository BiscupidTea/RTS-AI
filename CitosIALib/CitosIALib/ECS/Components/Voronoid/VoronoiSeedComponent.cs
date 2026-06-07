using CitosIALib.Pathfinding;

namespace CitosIALib.ECS.Components
{
	public class VoronoiSeedComponent : ECSComponent
	{
		public VoronoiGroup Group;
		
		public bool Enabled;
		public bool CanBeDestroyed;
	}
}