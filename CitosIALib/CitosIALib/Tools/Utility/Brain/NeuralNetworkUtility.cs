using System;

namespace CitosIALib.Tools
{
	public static class NeuralNetworkUtility
	{
		public static float Tanh(float value)
		{
			return MathF.Tanh(value);
		}
		
		public static int CalculateGeneCount(int[] layerSizes)
		{
			int geneCount = 0;

			for (int layerIndex = 0; layerIndex < layerSizes.Length - 1; layerIndex++)
			{
				int currentLayerSize = layerSizes[layerIndex];
				int nextLayerSize = layerSizes[layerIndex + 1];

				geneCount += currentLayerSize * nextLayerSize;
				geneCount += nextLayerSize;
			}

			return geneCount;
		}
	}
}