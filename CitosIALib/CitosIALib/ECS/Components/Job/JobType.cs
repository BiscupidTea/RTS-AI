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

		//All
		Eat,
		Flee,
	}
}