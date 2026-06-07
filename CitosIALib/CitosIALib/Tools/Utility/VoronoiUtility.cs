using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib;
using CitosIALib.ECS.Components;

public static class VoronoiUtility
{
	public static bool MarkDirtyByGroup(ConcurrentDictionary<uint, VoronoiMapComponent> maps, VoronoiGroup group)
	{
		bool found = false;

		foreach (KeyValuePair<uint, VoronoiMapComponent> pair in maps)
		{
			VoronoiMapComponent map = pair.Value;

			if (map.Key.Group != group)
			{
				continue;
			}

			map.IsDirty = true;
			found = true;
		}

		return found;
	}

	public static void MarkSeedDirty(ConcurrentDictionary<uint, VoronoiMapComponent> maps, VoronoiGroup group, uint seedEntity)
	{
		foreach (KeyValuePair<uint, VoronoiMapComponent> pair in maps)
		{
			VoronoiMapComponent map = pair.Value;

			if (map.Key.Group != group)
			{
				continue;
			}

			map.DirtySeeds.Add(seedEntity);
		}
	}
}