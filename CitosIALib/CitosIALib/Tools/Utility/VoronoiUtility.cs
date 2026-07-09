using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;

public static class VoronoiUtility
{
	public static void MarkDirtyByGroup(ConcurrentDictionary<uint, VoronoiMapComponent> maps, VoronoiGroup group)
	{
		foreach (KeyValuePair<uint, VoronoiMapComponent> pair in maps)
		{
			VoronoiMapComponent map = pair.Value;

			if (map.Key.Group != group)
			{
				continue;
			}

			map.IsDirty = true;
		}
	}
}