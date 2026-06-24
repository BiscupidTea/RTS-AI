using CitosIALib.Save;

namespace CitosIALib.ECS.Systems
{
	public sealed class GenerationPoolComponent : ECSComponent
	{
		public EntityType Species;

		public int Generation;

		public SavedAnimal[] Animals;
	}
}