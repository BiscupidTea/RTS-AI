using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class ConstructionBuildSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, BuilderComponent> builderComponents;
		private ConcurrentDictionary<uint, ConstructionProgressComponent> constructionProgressComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, DeliveryRequestComponent> deliveryRequests;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			builderComponents = EcsManager.GetComponents<BuilderComponent>();
			constructionProgressComponents = EcsManager.GetComponents<ConstructionProgressComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			deliveryRequests = EcsManager.GetComponents<DeliveryRequestComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(builderComponents, pair =>
			{
				uint entity = pair.Key;
				BuilderComponent builder = pair.Value;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Build)
				{
					return;
				}
				
				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (builder.TargetConstructionSite == 0)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
					return;
				}

				if (!constructionProgressComponents.TryGetValue(builder.TargetConstructionSite, out ConstructionProgressComponent progress))
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
					return;
				}

				if (!inventoryComponents.TryGetValue(entity, out InventoryComponent inventory))
				{
					return;
				}

				float nextPercent = progress.ProgressPercent + 1f;
				int targetWood = (int)(progress.RequiredWood * (nextPercent / 100f));
				int targetGold = (int)(progress.RequiredGold * (nextPercent / 100f));
				int woodToConsume = targetWood - progress.ConsumedWood;
				int goldToConsume = targetGold - progress.ConsumedGold;

				if (inventory.Food <= 0)
				{
					StartStrike(fsm, entity, ResourceType.Food, inventory.MaxFood);
					return;
				}

				if (inventory.Wood < woodToConsume)
				{
					StartStrike(fsm, entity, ResourceType.Wood, inventory.MaxWood - inventory.Wood);
					return;
				}

				if (inventory.Gold < goldToConsume)
				{
					StartStrike(fsm, entity, ResourceType.Gold, inventory.MaxGold - inventory.Gold);
					return;
				}

				builder.ProgressTimer += deltaTime;

				if (builder.ProgressTimer < builder.TimePerPercent)
				{
					return;
				}

				builder.ProgressTimer -= builder.TimePerPercent;

				inventory.Wood -= woodToConsume;
				inventory.Gold -= goldToConsume;
				inventory.Food -= 1;

				progress.ConsumedWood += woodToConsume;
				progress.ConsumedGold += goldToConsume;

				progress.ProgressPercent = nextPercent;

				if (progress.ProgressPercent < 100f)
				{
					return;
				}

				progress.ProgressPercent = 100f;
				progress.Completed = true;
			});
		}

		private void StartStrike(FSMComponent fsm, uint entity, ResourceType resourceType, int amount)
		{
			Log.LogMessage($"starting strike for: {resourceType} with {amount}");

			fsm.transitionTransitionsFlag = TransitionsFlags.ToStrike;

			uint requestEntity = EcsManager.CreateEntity();

			DeliveryRequestComponent request = new DeliveryRequestComponent();
			request.RequesterEntity = entity;

			request.ResourceType = resourceType;
			request.Amount = amount;

			request.Reserved = false;
			request.Completed = false;

			EcsManager.AddComponent(requestEntity, request);
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;

			builderComponents = null;
			constructionProgressComponents = null;
			inventoryComponents = null;
			deliveryRequests = null;
		}

		public override void Dispose()
		{
		}
	}
}