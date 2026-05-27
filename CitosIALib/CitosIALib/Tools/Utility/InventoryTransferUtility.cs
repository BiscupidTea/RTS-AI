using CitosIALib.ECS.Components;

namespace CitosIALib.Tools
{
	public static class InventoryTransferUtility
	{
		public static int Transfer(InventoryComponent fromInventory, InventoryComponent toInventory, ResourceType resourceType, int amount)
		{
			if (amount <= 0)
			{
				return 0;
			}

			lock (fromInventory)
			{
				lock (toInventory)
				{
					int available = GetCurrentAmount(fromInventory, resourceType);

					if (available <= 0)
					{
						return 0;
					}

					int targetCapacity = GetMaxAmount(toInventory, resourceType);
					int targetCurrent = GetCurrentAmount(toInventory, resourceType);

					int freeSpace = targetCapacity - targetCurrent;

					if (freeSpace <= 0)
					{
						return 0;
					}

					int transferAmount = amount;

					if (transferAmount > available)
					{
						transferAmount = available;
					}

					if (transferAmount > freeSpace)
					{
						transferAmount = freeSpace;
					}

					AddResource(fromInventory, resourceType, -transferAmount);
					AddResource(toInventory, resourceType, transferAmount);

					return transferAmount;
				}
			}
		}

		public static int TransferAll(InventoryComponent fromInventory, InventoryComponent toInventory, ResourceType resourceType)
		{
			int amount = GetCurrentAmount(fromInventory, resourceType);
			return Transfer(fromInventory, toInventory, resourceType, amount);
		}

		public static int GetCurrentAmount(InventoryComponent inventory, ResourceType resourceType)
		{
			switch (resourceType)
			{
				case ResourceType.Food:
					return inventory.Food;

				case ResourceType.Wood:
					return inventory.Wood;

				case ResourceType.Gold:
					return inventory.Gold;
			}

			return 0;
		}

		public static int GetMaxAmount(InventoryComponent inventory, ResourceType resourceType)
		{
			switch (resourceType)
			{
				case ResourceType.Food:
					return inventory.MaxFood;

				case ResourceType.Wood:
					return inventory.MaxWood;

				case ResourceType.Gold:
					return inventory.MaxGold;
			}

			return 0;
		}

		public static void AddResource(InventoryComponent inventory, ResourceType resourceType, int amount)
		{
			switch (resourceType)
			{
				case ResourceType.Food:
					inventory.Food += amount;
					break;

				case ResourceType.Wood:
					inventory.Wood += amount;
					break;

				case ResourceType.Gold:
					inventory.Gold += amount;
					break;
			}
		}
	}
}