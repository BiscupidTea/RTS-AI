using System.Collections.Generic;

namespace CitosIALib.ECS.Systems
{
	public sealed class AnimalCandidate
	{
		public uint Entity;
		public float Fitness;
		public List<BrainCandidate> Brains = new List<BrainCandidate>();
	}
}