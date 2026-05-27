namespace CitosIALib.ECS.Components
{
	public enum JobType : sbyte
	{
		None,

		//Worker
		ChopWood,
		MineGold,
		Fish,
		DepositResources,
		
		//Builder
		Build,
		
		//Caravan
		DeliverResources,
		PickUpResources,
		DropOffResources,

		//All
		Eat,
		Flee,
	}
}