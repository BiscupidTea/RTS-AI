using System.Collections.Generic;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class AnimalCandidate
	{
		public float Fitness;
		public Dictionary<BrainType, float[]> Brains =  new Dictionary<BrainType, float[]>();
	}
}