using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class ConstructionAvailabilitySystem : ECSSystem
	{
		private ConcurrentDictionary<uint, ConstructionSiteComponent> constructionSiteComponents;
		private ConcurrentDictionary<uint, VoronoiSeedComponent> voronoiSeedComponents;

		public override void Initialize()
		{
			
		}

		public override void PreExecute(float deltaTime)
		{
			constructionSiteComponents = EcsManager.GetComponents<ConstructionSiteComponent>();
			voronoiSeedComponents = EcsManager.GetComponents<VoronoiSeedComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, ConstructionSiteComponent> pair in constructionSiteComponents)
			{
				uint entity = pair.Key;
				ConstructionSiteComponent site = pair.Value;

				if (!voronoiSeedComponents.TryGetValue(entity, out VoronoiSeedComponent seed))
				{
					continue;
				}

				bool hasFreeSlot = false;

				for (int i = 0; i < site.Slots.Length; i++)
				{
					if (site.Slots[i].WorkerId == 0)
					{
						hasFreeSlot = true;
						break;
					}
				}

				if (seed.Enabled == hasFreeSlot)
				{
					continue;
				}

				seed.Enabled = hasFreeSlot;

				ConcurrentDictionary<uint, VoronoiMapComponent> maps = EcsManager.GetComponents<VoronoiMapComponent>();

				VoronoiUtility.MarkSeedDirty(maps, seed.Group, entity);
			}
		}

		public override void PostExecute(float deltaTime)
		{
			constructionSiteComponents = null;
			voronoiSeedComponents = null;
		}

		public override void Dispose()
		{

		}
	}
}