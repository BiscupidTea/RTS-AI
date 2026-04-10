using System;
using System.IO;

namespace CitosIALib.Genetics
{
    [Serializable]
    public class GeneticData
    {
        public int[] BrainLayers;
        public int WeightsCount;

        public float mutationChance;
        public float mutationRate;

        public int eliteCount;

        public float totalFitness;
        public int generationStalled;

        public Genome[] lastGenome;

        public GeneticData()
        {
        }

        public GeneticData(byte[] data, ref int offset)
        {
            BrainLayers = ReadIntArray(data, ref offset);
            WeightsCount = ReadInt(data, ref offset);

            mutationChance = ReadFloat(data, ref offset);
            mutationRate = ReadFloat(data, ref offset);

            eliteCount = ReadInt(data, ref offset);

            totalFitness = ReadFloat(data, ref offset);
            generationStalled = ReadInt(data, ref offset);

            int genomeCount = ReadInt(data, ref offset);
            lastGenome = new Genome[genomeCount];

            for (int i = 0; i < genomeCount; i++)
            {
                int genomeSize = ReadInt(data, ref offset);
                Genome genome = new Genome();
                genome.genome = new float[genomeSize];

                for (int j = 0; j < genomeSize; j++)
                {
                    genome.genome[j] = ReadFloat(data, ref offset);
                }

                genome.fitness = ReadFloat(data, ref offset);
                lastGenome[i] = genome;
            }
        }

        public byte[] Serialize()
        {
            MemoryStream stream = new MemoryStream();

            WriteIntArray(stream, BrainLayers);
            WriteInt(stream, WeightsCount);

            WriteFloat(stream, mutationChance);
            WriteFloat(stream, mutationRate);

            WriteInt(stream, eliteCount);

            WriteFloat(stream, totalFitness);
            WriteInt(stream, generationStalled);

            if (lastGenome == null)
            {
                WriteInt(stream, 0);
            }
            else
            {
                WriteInt(stream, lastGenome.Length);

                for (int i = 0; i < lastGenome.Length; i++)
                {
                    Genome genome = lastGenome[i];

                    WriteInt(stream, genome.genome.Length);

                    for (int j = 0; j < genome.genome.Length; j++)
                    {
                        WriteFloat(stream, genome.genome[j]);
                    }

                    WriteFloat(stream, genome.fitness);
                }
            }

            return stream.ToArray();
        }

        public static int CalculateWeights(int[] layers)
        {
            int count = 0;

            for (int i = 0; i < layers.Length - 1; i++)
            {
                count += layers[i] * layers[i + 1];
            }

            return count;
        }

        private int ReadInt(byte[] data, ref int offset)
        {
            int value = BitConverter.ToInt32(data, offset);
            offset += 4;
            return value;
        }

        private float ReadFloat(byte[] data, ref int offset)
        {
            float value = BitConverter.ToSingle(data, offset);
            offset += 4;
            return value;
        }

        private int[] ReadIntArray(byte[] data, ref int offset)
        {
            int length = ReadInt(data, ref offset);
            int[] array = new int[length];

            for (int i = 0; i < length; i++)
            {
                array[i] = ReadInt(data, ref offset);
            }

            return array;
        }

        private void WriteInt(Stream stream, int value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            stream.Write(bytes, 0, bytes.Length);
        }

        private void WriteFloat(Stream stream, float value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            stream.Write(bytes, 0, bytes.Length);
        }

        private void WriteIntArray(Stream stream, int[] array)
        {
            if (array == null)
            {
                WriteInt(stream, 0);
                return;
            }

            WriteInt(stream, array.Length);

            for (int i = 0; i < array.Length; i++)
            {
                WriteInt(stream, array[i]);
            }
        }
    }
}