namespace CitosIALib.ECS.Components
{
	public enum BrainType : byte
	{
		None,

		// Rabbit
		RabbitFSM,
		RabbitMoveToFood,
		RabbitEscape,

		// Lion
		LionFSM,
		LionHuntRabbit,
		LionHuntCaravan
	}
}