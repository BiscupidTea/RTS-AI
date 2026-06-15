namespace CitosIALib.Save
{
	public sealed class RabbitGenerationData
	{
		public int Generation;

		public int[] RabbitFSMLayers;
		public SavedGenome[] RabbitFSMGenomes;

		public int[] RabbitEscapeLayers;
		public SavedGenome[] RabbitEscapeGenomes;
	}
}