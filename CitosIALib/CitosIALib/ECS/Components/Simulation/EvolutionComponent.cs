namespace CitosIALib.ECS.Components
{
	public sealed class EvolutionComponent : ECSComponent
	{
		public int RabbitPopulation;
		public int LionPopulation;

		public int EliteCount;

		public float RollbackPercentage;
		public float StagnationPercentage;
	}
}