using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class BrainCandidate
	{
		public BrainType Type;

		public float[] Genes;

		public int[] LayerSizes;
	}
}