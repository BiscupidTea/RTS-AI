using System;

namespace CitosIALib.Tools
{
	public sealed class RandomService : IService
	{
		public bool IsPersistance => true;
		public int Seed { get; }

		public Random Random { get; }

		public RandomService(int seed)
		{
			Seed = seed;
			Random = new Random(seed);
		}
	}
}