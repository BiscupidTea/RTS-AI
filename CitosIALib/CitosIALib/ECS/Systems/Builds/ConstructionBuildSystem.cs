using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class ConstructionBuildSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, BuilderComponent> builderComponents;
		private ConcurrentDictionary<uint, ConstructionProgressComponent> constructionProgressComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			builderComponents = EcsManager.GetComponents<BuilderComponent>();
			constructionProgressComponents = EcsManager.GetComponents<ConstructionProgressComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();

			foreach (KeyValuePair<uint, BuilderComponent> pair in builderComponents)
			{
				uint entity = pair.Key;
				BuilderComponent builder = pair.Value;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm) ||
				    fsm.currentBehaviour != Behaviours.Build ||
				    fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				if (!inventoryComponents.ContainsKey(entity))
				{
					continue;
				}

				if (builder.TargetConstructionSite == 0)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
					continue;
				}

				if (!constructionProgressComponents.ContainsKey(builder.TargetConstructionSite))
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToSearch;
					continue;
				}

				entityExecute.Add(entity);
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityExecute, pair =>
			{
				uint Entity() => pair;

				BuilderComponent Builder() => builderComponents[Entity()];
				InventoryComponent Inventory() => inventoryComponents[Entity()];
				ConstructionProgressComponent Progress() => constructionProgressComponents[Builder().TargetConstructionSite];

				float nextPercent = Progress().ProgressPercent + 1f;
				int targetWood = (int)(Progress().RequiredWood * (nextPercent / 100f));
				int targetGold = (int)(Progress().RequiredGold * (nextPercent / 100f));
				int woodToConsume = targetWood - Progress().ConsumedWood;
				int goldToConsume = targetGold - Progress().ConsumedGold;

				if (Inventory().Food <= 0)
				{
					StartStrike(Entity(), ResourceType.Food, Inventory().MaxFood);
					return;
				}

				if (Inventory().Wood < woodToConsume)
				{
					StartStrike(Entity(), ResourceType.Wood, Inventory().MaxWood - Inventory().Wood);
					return;
				}

				if (Inventory().Gold < goldToConsume)
				{
					StartStrike(Entity(), ResourceType.Gold, Inventory().MaxGold - Inventory().Gold);
					return;
				}

				Builder().ProgressTimer += deltaTime;

				if (Builder().ProgressTimer < Builder().TimePerPercent)
				{
					return;
				}

				Builder().ProgressTimer -= Builder().TimePerPercent;

				Inventory().Wood -= woodToConsume;
				Inventory().Gold -= goldToConsume;
				Inventory().Food--;

				Progress().ConsumedWood += woodToConsume;
				Progress().ConsumedGold += goldToConsume;
				Progress().ProgressPercent = nextPercent;

				if (Progress().ProgressPercent >= 100f)
				{
					Progress().ProgressPercent = 100f;
					Progress().Completed = true;
				}
			});
		}

		private void StartStrike(uint entity, ResourceType resourceType, int amount)
		{
			fsmComponents[entity].transitionTransitionsFlag = TransitionsFlags.ToStrike;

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

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			fsmComponents = null;

			builderComponents = null;
			constructionProgressComponents = null;
			inventoryComponents = null;

			entityExecute = null;
		}
	}
}