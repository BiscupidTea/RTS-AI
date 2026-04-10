using System;

namespace CitosIALib.Genetics
{
    [Serializable]
    public class Genome
    {
        public float[] genome;
        public float fitness;

        public Genome(int size)
        {
            genome = new float[size];

            for (int i = 0; i < size; i++)
            {
                genome[i] = RandomRange(-1f, 1f);
            }
        }

        public Genome()
        {
        }

        private float RandomRange(float min, float max)
        {
            Random random = new Random();
            return (float)(random.NextDouble() * (max - min) + min);
        }
    }
}