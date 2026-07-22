using System;
using CitosIALib.ECS.Components;

namespace CitosIALib.Tools
{
	public static class UnitCreationValue
	{
		private static (int wood, int gold, int food, bool canCreate) GetUnitValue(EntityType entityType)
		{
			(int wood, int gold, int food, bool canCreate) value = (0, 0, 0, false);

			switch (entityType)
			{
				case EntityType.Villager:
					value.wood = 2;
					value.gold = 5;
					value.food = 10;
					value.canCreate = true;
					break;
				case EntityType.Builder:
					value.wood = 15;
					value.gold = 8;
					value.food = 10;
					value.canCreate = true;
					break;
				case EntityType.Caravan:
					value.wood = 30;
					value.gold = 20;
					value.food = 5;
					value.canCreate = true;
					break;
				case EntityType.ConstructionSite:
					value.wood = 200;
					value.gold = 200;
					value.food = 0;
					value.canCreate = true;
					break;
				default:
					//Log.LogMessage("Unit dont have value" + entityType);
					break;
			}

			return value;
		}

		public static bool CanCreateUnit(EntityType entityType, int wood, int gold, int food)
		{
			(int wood, int gold, int food, bool canCreate) value = GetUnitValue(entityType);
			
			if (!value.canCreate)
			{
				return false;	
			}
			
			return value.wood <= wood && value.gold <= gold && value.food <= food;
		}
		
		public static bool TryConsumeResources(EntityType entityType, InventoryComponent inventory)
		{
			(int wood, int gold, int food, bool canCreate) value = GetUnitValue(entityType);

			if (!value.canCreate)
			{
				return false;
			}

			if (inventory.Wood < value.wood ||
			    inventory.Gold < value.gold ||
			    inventory.Food < value.food)
			{
				return false;
			}

			inventory.Wood -= value.wood;
			inventory.Gold -= value.gold;
			inventory.Food -= value.food;

			return true;
		}
	}
}