using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class TransferResourcesSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, TransferResourcesComponent> transferComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
			transferComponents = EcsManager.GetComponents<TransferResourcesComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(transferComponents, pair =>
			{
				uint entity = pair.Key;

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.TransferResources)
				{
					return;
				}

				TransferResourcesComponent transfer = pair.Value;

				if (transfer.Completed)
				{
					return;
				}

				if (!inventoryComponents.TryGetValue(transfer.SourceInventoryEntity, out InventoryComponent sourceInventory))
				{
					//Log.LogMessage("Failed to get source inventory entity " + transfer.SourceInventoryEntity);
					return;
				}

				if (!inventoryComponents.TryGetValue(transfer.TargetInventoryEntity, out InventoryComponent targetInventory))
				{
					//Log.LogMessage("Failed to get target inventory entity " + transfer.TargetInventoryEntity);
					return;
				}

				int transferredAmount = 0;

				if (transfer.Mode == ResourceTransferMode.Transfer)
				{
					if (transfer.TransferAll)
					{
						transferredAmount =
							InventoryTransferUtility.TransferAll(sourceInventory, targetInventory, transfer.ResourceType);
					}
					else
					{
						transferredAmount =
							InventoryTransferUtility.Transfer(sourceInventory, targetInventory, transfer.ResourceType, transfer.Amount);
					}
				}
				else if (transfer.Mode == ResourceTransferMode.Withdraw)
				{
					if (transfer.TransferAll)
					{
						transferredAmount =
							InventoryTransferUtility.TransferAll(targetInventory, sourceInventory, transfer.ResourceType);
					}
					else
					{
						transferredAmount =
							InventoryTransferUtility.Transfer(targetInventory, sourceInventory, transfer.ResourceType, transfer.Amount);
					}
				}
				
				//Log.LogMessage($"[TransferSystem] Transferred={transferredAmount}");
				
				transfer.Completed = true;
				fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;
			transferComponents = null;
			inventoryComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}