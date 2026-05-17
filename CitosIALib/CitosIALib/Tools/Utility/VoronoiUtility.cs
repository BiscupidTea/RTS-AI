using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.Pathfinding;

namespace CitosIALib.Tools
{
	public static class VoronoiUtility
	{
		public static void MarkDirtyByEntityType(ConcurrentDictionary<uint, VoronoiMapComponent> maps, EntityType entityType)
		{
			foreach (KeyValuePair<uint, VoronoiMapComponent> pair in maps)
			{
				VoronoiMapComponent map = pair.Value;

				if (map.Key.Mode != VoronoiMode.Entity)
				{
					continue;
				}

				if (map.Key.TargetEntityType != entityType)
				{
					continue;
				}

				map.IsDirty = true;
			}
		}

		public static void MarkSeedDirty(ConcurrentDictionary<uint, VoronoiMapComponent> maps, EntityType entityType, uint seedEntity)
		{
			foreach (KeyValuePair<uint, VoronoiMapComponent> pair in maps)
			{
				VoronoiMapComponent map = pair.Value;

				if (map.Key.Mode != VoronoiMode.Entity)
				{
					continue;
				}

				if (map.Key.TargetEntityType != entityType)
				{
					continue;
				}

				map.DirtySeeds.Add(seedEntity);
			}
		}
	}
}