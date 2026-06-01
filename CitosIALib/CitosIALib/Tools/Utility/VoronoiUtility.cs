using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib;
using CitosIALib.ECS.Components;

public static class VoronoiUtility
{
	public static bool MarkDirtyByEntityType(ConcurrentDictionary<uint, VoronoiMapComponent> maps, EntityType entityType)
	{
		bool found = false;

		foreach (KeyValuePair<uint, VoronoiMapComponent> pair in maps)
		{
			VoronoiMapComponent map = pair.Value;

			if (map.Key.TargetEntityType != entityType)
			{
				continue;
			}

			map.IsDirty = true;
			found = true;
		}

		return found;
	}

	public static void MarkSeedDirty(ConcurrentDictionary<uint, VoronoiMapComponent> maps, EntityType entityType, uint seedEntity)
	{
		foreach (KeyValuePair<uint, VoronoiMapComponent> pair in maps)
		{
			VoronoiMapComponent map = pair.Value;

			if (map.Key.TargetEntityType != entityType)
			{
				continue;
			}

			map.DirtySeeds.Add(seedEntity);
		}
	}
}