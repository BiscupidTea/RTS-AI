using System;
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

			AddDirtySeed(map, seedEntity);
		}
	}
	
	public static void AddDirtySeed(VoronoiMapComponent map, uint seedEntity)
	{
		lock (map)
		{
			for (int i = 0; i < map.DirtySeedCount; i++)
			{
				if (map.DirtySeeds[i] == seedEntity)
				{
					return;
				}
			}

			if (map.DirtySeedCount >= map.DirtySeeds.Length)
			{
				int newSize = map.DirtySeeds.Length == 0 ? 8 : map.DirtySeeds.Length * 2;

				Array.Resize(ref map.DirtySeeds, newSize);
			}

			map.DirtySeeds[map.DirtySeedCount] = seedEntity;
			map.DirtySeedCount++;
		}
	}
}