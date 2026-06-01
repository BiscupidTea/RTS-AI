using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class ResourceSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, ResourceAmountComponent> resourceAmountComponents;
		private ConcurrentDictionary<uint, ResourceSourceComponent> resourceSourceComponents;

		private ConcurrentDictionary<uint, NodeBlockedComponent> nodeBlockedComponents;

		private ConcurrentDictionary<uint, VoronoiSeedComponent> voronoiSeedComponents;
		private ConcurrentDictionary<uint, VoronoiMapComponent> voronoiMapComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			resourceAmountComponents = EcsManager.GetComponents<ResourceAmountComponent>();
			resourceSourceComponents = EcsManager.GetComponents<ResourceSourceComponent>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			nodeBlockedComponents = EcsManager.GetComponents<NodeBlockedComponent>();

			voronoiSeedComponents = EcsManager.GetComponents<VoronoiSeedComponent>();
			voronoiMapComponents = EcsManager.GetComponents<VoronoiMapComponent>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(resourceAmountComponents, pair =>
			{
				uint resourceEntity = pair.Key;

				ResourceAmountComponent resourceAmount = pair.Value;

				RefreshResourceAvailability(resourceEntity);

				if (!resourceAmount.Infinite)
				{
					if (resourceAmount.CurrentAmount <= 0 &&
					    !resourceAmount.CleanUp)
					{
						resourceAmount.CleanUp = true;

						DisableSeed(resourceEntity);
					}
				}

				TryDestroyResource(resourceEntity, resourceAmount);
			});
		}

		private void TryDestroyResource(uint resourceEntity, ResourceAmountComponent resourceAmount)
		{
			if (!resourceAmount.CleanUp)
			{
				return;
			}

			if (!voronoiSeedComponents.TryGetValue(resourceEntity, out VoronoiSeedComponent seed))
			{
				return;
			}

			if (!seed.CanBeDestroyed)
			{
				return;
			}

			if (EcsManager.HasComponent<DestroyComponent>(resourceEntity))
			{
				return;
			}

			EcsManager.AddComponent(resourceEntity, new DestroyComponent());
		}

		private void RefreshResourceAvailability(uint resourceEntity)
		{
			if (!resourceSourceComponents.TryGetValue(resourceEntity, out ResourceSourceComponent resource))
			{
				return;
			}

			if (!voronoiSeedComponents.TryGetValue(resourceEntity, out VoronoiSeedComponent seed))
			{
				return;
			}

			bool hasFreeSlot = false;

			foreach (ReservationSlot slot in resource.Slots)
			{
				if (slot.WorkerId != 0)
				{
					continue;
				}

				if (nodeBlockedComponents.TryGetValue(slot.NodeId, out NodeBlockedComponent blocked))
				{
					if (blocked.IsBlocked)
					{
						continue;
					}
				}

				hasFreeSlot = true;
				break;
			}

			if (seed.Enabled == hasFreeSlot)
			{
				return;
			}

			bool wasEnabled = seed.Enabled;

			seed.Enabled = hasFreeSlot;

			if (!entityTypeComponents.TryGetValue(resourceEntity, out EntityTypeComponent type))
			{
				return;
			}

			if (!wasEnabled && hasFreeSlot)
			{
				VoronoiUtility.MarkDirtyByEntityType(voronoiMapComponents, type.EntityType);
			}
			else
			{
				VoronoiUtility.MarkSeedDirty(voronoiMapComponents, type.EntityType, resourceEntity);
			}
		}

		private void DisableSeed(uint resourceEntity)
		{
			if (!voronoiSeedComponents.TryGetValue(resourceEntity, out VoronoiSeedComponent seed))
			{
				return;
			}

			if (!seed.Enabled)
			{
				return;
			}

			seed.Enabled = false;

			if (entityTypeComponents.TryGetValue(resourceEntity, out EntityTypeComponent type))
			{
				VoronoiUtility.MarkSeedDirty(voronoiMapComponents, type.EntityType, resourceEntity);
			}
		}

		public override void PostExecute(float deltaTime)
		{
			resourceAmountComponents = null;
			resourceSourceComponents = null;

			fsmComponents = null;
			nodeBlockedComponents = null;

			voronoiSeedComponents = null;
			voronoiMapComponents = null;
			entityTypeComponents = null;
		}
		
		public override void Dispose()
		{
		}
	}
}