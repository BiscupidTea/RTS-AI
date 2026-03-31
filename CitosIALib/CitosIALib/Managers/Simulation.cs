using CitosIALib.Agents;
using CitosIALib.Brains;
using CitosIALib.ECS;
using Random = System.Random;
using Vector2 = System.Numerics.Vector2;

namespace CitosIALib
{
    [Serializable]
    public class Simulation
    {
        private int currentGeneration = 0;

        private int totalHerbivores;
        private int totalCarnivores;
        private int totalElite;

        private float mutationChance;
        private float mutationRate;

        private int generationLifeTime;
        private int currentTurn = 0;

        public float averageHerbivoreFitness = 0;
        public float averageCarnivoreFitness = 0;

        public int finalHerbivoreAlive = 0;
        public int finalCarnivoreAlive = 0;

        public event Action<int, float, int, float> OnFitnessCalculated;

        //Agents
        public List<AgentHerbivore> Herbivore = new List<AgentHerbivore>();
        public List<AgentCarnivore> Carnivore = new List<AgentCarnivore>();
        public List<AgentPlant> Plants = new List<AgentPlant>();

        //Herbivore Brains
        private List<Brains.Brain> herbivoreMainBrain = new List<Brains.Brain>();
        private List<Brains.Brain> herbivoreMoveFoodBrain = new List<Brains.Brain>();
        private List<Brains.Brain> herbivoreMoveEscapeBrain = new List<Brains.Brain>();
        private List<Brains.Brain> herbivoreEatBrain = new List<Brains.Brain>();

        //Carnivore Brains
        private List<Brains.Brain> carnivoreMainBrain = new List<Brains.Brain>();
        private List<Brains.Brain> carnivoreMoveBrain = new List<Brains.Brain>();
        private List<Brains.Brain> carnivoreEatBrain = new List<Brains.Brain>();

        //Save Brain Data
        private List<BrainData> herbivoreData;
        private List<BrainData> carnivoreData;

        //Genetics Algorithm
        private GeneticData HeMainBrain;
        private GeneticData HeMoveFoodBrain;
        private GeneticData HeMoveEscapeBrain;
        private GeneticData HeEatBrain;
        private GeneticData CaMainBrain;
        private GeneticData CaMoveBrain;
        private GeneticData CaEatBrain;

        public string fileToLoad;
        public string fileExtension;
        public string filepath;

        public List<GeneticData> data = new List<GeneticData>();
        Random random = new Random();

        public bool isActive;
        private Dictionary<uint, Brains.Brain> entities;
        private SaveDataSystem manager = new SaveDataSystem();

        public Simulation(List<BrainData> herbivoreData, List<BrainData> carnivoreData,
            int totalHerbivores, int totalCarnivores, int totalElite,
            float mutationChance, float mutationRate, int generationLifeTime)
        {
            //Data
            this.herbivoreData = herbivoreData;
            this.carnivoreData = carnivoreData;

            //Settings
            this.generationLifeTime = generationLifeTime;

            this.totalHerbivores = totalHerbivores;
            this.totalCarnivores = totalCarnivores;
            
            this.totalElite = totalElite;
            this.mutationChance = mutationChance;
            this.mutationRate = mutationRate;

            ECSManager.Init();
            CreateEntities();
            entities = new Dictionary<uint, Brains.Brain>();
            CreateECSEntities();
            CreateNewGeneration();
        }

        private void CreateEntities()
        {
            for (int i = 0; i < totalHerbivores; i++)
            {
                Herbivore.Add(new AgentHerbivore(this, herbivoreData[0].CreateBrain(),
                    herbivoreData[1].CreateBrain(), herbivoreData[2].CreateBrain(), herbivoreData[3].CreateBrain()));

                herbivoreMainBrain.Add(Herbivore[i].mainBrain);
                herbivoreMoveFoodBrain.Add(Herbivore[i].moveToFoodBrain);
                herbivoreMoveEscapeBrain.Add(Herbivore[i].moveToEscapeBrain);
                herbivoreEatBrain.Add(Herbivore[i].eatBrain);
            }

            for (int i = 0; i < totalCarnivores; i++)
            {
                Carnivore.Add(new AgentCarnivore(this, carnivoreData[0].CreateBrain(),
                    carnivoreData[1].CreateBrain(), carnivoreData[2].CreateBrain()));
                carnivoreMainBrain.Add(Carnivore[i].mainBrain);
                carnivoreMoveBrain.Add(Carnivore[i].moveToFoodBrain);
                carnivoreEatBrain.Add(Carnivore[i].eatBrain);
            }

            HeMainBrain = new GeneticData(totalElite, mutationChance, mutationRate, herbivoreMainBrain[0]);
            HeEatBrain = new GeneticData(totalElite, mutationChance, mutationRate, herbivoreEatBrain[0]);
            HeMoveFoodBrain = new GeneticData(totalElite, mutationChance, mutationRate, herbivoreMoveFoodBrain[0]);
            HeMoveEscapeBrain = new GeneticData(totalElite, mutationChance, mutationRate, herbivoreMoveEscapeBrain[0]);
            CaMainBrain = new GeneticData(totalElite, mutationChance, mutationRate, carnivoreMainBrain[0]);
            CaEatBrain = new GeneticData(totalElite, mutationChance, mutationRate, carnivoreEatBrain[0]);
            CaMoveBrain = new GeneticData(totalElite, mutationChance, mutationRate, carnivoreMoveBrain[0]);

            data.Add(HeMainBrain);
            data.Add(HeMoveEscapeBrain);
            data.Add(HeMoveFoodBrain);
            data.Add(HeEatBrain);

            data.Add(CaMainBrain);
            data.Add(CaMoveBrain);
            data.Add(CaEatBrain);

            foreach (GeneticData geneticData in data)
            {
                manager.AddDataset(geneticData);
            }

            for (int i = 0; i < totalHerbivores * 2; i++)
            {
                Plants.Add(new AgentPlant(this));
            }
        }

        private void CreateECSEntities()
        {
            for (int i = 0; i < totalHerbivores; i++)
            {
                CreateEntity(Herbivore[i].mainBrain);
                CreateEntity(Herbivore[i].moveToFoodBrain);
                CreateEntity(Herbivore[i].moveToEscapeBrain);
                CreateEntity(Herbivore[i].eatBrain);
            }

            for (int i = 0; i < totalCarnivores; i++)
            {
                CreateEntity(Carnivore[i].mainBrain);
                CreateEntity(Carnivore[i].moveToFoodBrain);
                CreateEntity(Carnivore[i].eatBrain);
            }
        }

        private void CreateEntity(Brains.Brain brain)
        {
            uint entityID = ECSManager.CreateEntity();
            ECSManager.AddComponent<InputLayerComponent>(entityID, new InputLayerComponent(brain.GetInputLayer()));
            ECSManager.AddComponent<HiddenLayerComponent>(entityID, new HiddenLayerComponent(brain.GetHiddenLayers()));
            ECSManager.AddComponent<OutputLayerComponent>(entityID, new OutputLayerComponent(brain.GetOutputLayer()));

            ECSManager.AddComponent<OutputComponent>(entityID, new OutputComponent(brain.outputs));
            ECSManager.AddComponent<InputComponent>(entityID, new InputComponent(brain.inputs, brain.InputsCount));

            ECSManager.AddComponent<BiasComponent>(entityID, new BiasComponent(brain.bias));
            ECSManager.AddComponent<SigmoidComponent>(entityID, new SigmoidComponent(brain.p));
            entities.Add(entityID, brain);
        }

        public void UpdateSimulation(float deltaTime)
        {
            if (currentTurn < generationLifeTime)
            {
                SettingBrain(deltaTime);
                UpdateInputs();
                ECSManager.Tick(deltaTime);
                UpdateOutputs(deltaTime);
                currentTurn++;
            }
            else
            {
                Epoch();
                CreateNewGeneration();
            }
        }

        private void Epoch()
        {
            foreach (GeneticData geneticData in data)
            {
                geneticData.generationCount = currentGeneration;
            }

            EpochHerbivore();
            EpochCarnivore();

            OnFitnessCalculated?.Invoke(finalHerbivoreAlive, averageHerbivoreFitness,
                finalCarnivoreAlive, averageCarnivoreFitness);

            string file = $"{filepath}{currentGeneration}.{fileExtension}";
            manager.SaveAll(file);
            foreach (KeyValuePair<uint, Brains.Brain> entity in entities)
            {
                HiddenLayerComponent inputComponent = ECSManager.GetComponent<HiddenLayerComponent>(entity.Key);
                inputComponent.hiddenLayers = entity.Value.GetHiddenLayers();
                OutputLayerComponent outputComponent = ECSManager.GetComponent<OutputLayerComponent>(entity.Key);
                outputComponent.layer = entity.Value.GetOutputLayer();
            }

            averageHerbivoreFitness = 0;
            averageCarnivoreFitness = 0;
        }

        private void EpochHerbivore()
        {
            int count = 0;
            float totalFitness = 0f;

            foreach (AgentHerbivore current in Herbivore)
            {
                current.ApplyFitness();
                
                if (current.lives > 0 && current.hasEaten)
                {
                    count++;
                }
                else
                {
                    current.mainBrain.Set0Fitness();
                    current.eatBrain.Set0Fitness();
                    current.moveToFoodBrain.Set0Fitness();
                    current.moveToEscapeBrain.Set0Fitness();
                }
                
                totalFitness += current.mainBrain.fitness;
            }

            finalHerbivoreAlive = count;

            bool isGenerationDead = (count <= 1);
            averageHerbivoreFitness = count < 1 ? 0f : totalFitness / Herbivore.Count;

            EpochSingle(herbivoreMainBrain, isGenerationDead, HeMainBrain);
            EpochSingle(herbivoreMoveFoodBrain, isGenerationDead, HeMoveFoodBrain);
            EpochSingle(herbivoreMoveEscapeBrain, isGenerationDead, HeMoveEscapeBrain);
            EpochSingle(herbivoreEatBrain, isGenerationDead, HeEatBrain);
        }

        private void EpochCarnivore()
        {
            int count = 0;
            float totalFitness = 0f;

            foreach (AgentCarnivore current in Carnivore)
            {
                current.ApplyFitness();
                if (current.hasEaten)
                {
                    count++;
                    totalFitness += current.mainBrain.fitness;
                }
                else
                {
                    current.mainBrain.Set0Fitness();
                    current.eatBrain.Set0Fitness();
                    current.moveToFoodBrain.Set0Fitness();
                }
            }

            finalCarnivoreAlive = count;
            bool isGenerationDead = (count <= 1);
            averageCarnivoreFitness = isGenerationDead ? 0f : totalFitness;

            EpochSingle(carnivoreMainBrain, isGenerationDead, CaMainBrain);
            EpochSingle(carnivoreMoveBrain, isGenerationDead, CaMoveBrain);
            EpochSingle(carnivoreEatBrain, isGenerationDead, CaEatBrain);
        }

        private void EpochSingle(List<Brains.Brain> brains, bool force, GeneticData data)
        {
            Genome[] newGenomes = GeneticAlgorithm.Epoch(GetGenomes(brains), data, force);
            data.lastGenome = newGenomes;

            for (int i = 0; i < brains.Count; i++)
            {
                brains[i] = new Brains.Brain(data.brainStructure);
                brains[i].SetWeights(newGenomes[i].genome);
            }
        }

        private void RestoreSave()
        {
            List<GeneticData> dataToPaste = manager.GetAllDatasets();

            HeMainBrain = dataToPaste[0];
            HeEatBrain = dataToPaste[1];
            HeMoveEscapeBrain = dataToPaste[2];
            HeMoveFoodBrain = dataToPaste[3];
            CaMainBrain = dataToPaste[4];
            CaEatBrain = dataToPaste[5];
            CaMoveBrain = dataToPaste[6];

            manager.ClearDatasets();
            manager.AddDataset(HeMainBrain);
            manager.AddDataset(HeEatBrain);
            manager.AddDataset(HeMoveEscapeBrain);
            manager.AddDataset(HeMoveFoodBrain);
            manager.AddDataset(CaMainBrain);
            manager.AddDataset(CaEatBrain);
            manager.AddDataset(CaMoveBrain);


            currentGeneration = HeMainBrain.generationCount;
            RestoreBrainsData(herbivoreMainBrain, HeMainBrain);
            RestoreBrainsData(herbivoreEatBrain, HeEatBrain);
            RestoreBrainsData(herbivoreMoveEscapeBrain, HeMoveEscapeBrain);
            RestoreBrainsData(herbivoreMoveFoodBrain, HeMoveFoodBrain);
            RestoreBrainsData(carnivoreMainBrain, CaMainBrain);
            RestoreBrainsData(carnivoreEatBrain, CaEatBrain);
            RestoreBrainsData(carnivoreMoveBrain, CaMoveBrain);
            ResetPositions();
        }

        private void RestoreBrainsData(List<Brains.Brain> brains, GeneticData info)
        {
            for (int i = 0; i < brains.Count; i++)
            {
                int counter = i;
                if (counter >= info.lastGenome.Length)
                {
                    counter -= info.lastGenome.Length;
                }

                brains[counter] = new Brains.Brain(info.brainStructure);
                brains[counter].SetWeights(info.lastGenome[counter].genome);
            }
        }

        private static Genome[] GetGenomes(List<Brains.Brain> brains)
        {
            List<Genome> genomes = new List<Genome>();
            foreach (var brain in brains)
            {
                Genome genome = new Genome(brain.GetWeights());
                genome.fitness = brain.fitness;
                genomes.Add(genome);
            }

            return genomes.ToArray();
        }

        private void CreateNewGeneration()
        {
            currentGeneration++;
            ResetPositions();

            currentTurn = 0;
        }

        private void ResetPositions()
        {
            foreach (AgentHerbivore herb in Herbivore)
            {
                herb.Reset();
            }

            foreach (AgentCarnivore carn in Carnivore)
            {
                carn.Reset();
            }

            foreach (AgentPlant plant in Plants)
            {
                plant.Reset();
            }
        }

        public void SettingBrain(float deltaTime)
        {
            foreach (AgentHerbivore current in Herbivore)
            {
                current.SettingBrainUpdate(deltaTime);
            }

            foreach (AgentCarnivore current in Carnivore)
            {
                current.SettingBrainUpdate(deltaTime);
            }
        }

        private void UpdateInputs()
        {
            foreach (KeyValuePair<uint, Brains.Brain> entity in entities)
            {
                InputComponent inputComponent = ECSManager.GetComponent<InputComponent>(entity.Key);
                inputComponent.inputs = entity.Value.inputs;
            }
        }

        public void UpdateOutputs(float deltaTime)
        {
            foreach (KeyValuePair<uint, Brains.Brain> entity in entities)
            {
                OutputComponent output = ECSManager.GetComponent<OutputComponent>(entity.Key);
                entity.Value.outputs = output.output;
            }

            foreach (AgentHerbivore current in Herbivore)
            {
                current.Update(deltaTime);
            }

            foreach (AgentCarnivore current in Carnivore)
            {
                current.Update(deltaTime);
            }
        }

        public void Load()
        {
            manager.LoadAll(fileToLoad);
            RestoreSave();
            isActive = false;
            foreach (var entity in entities)
            {
                ECSManager.GetComponent<BiasComponent>(entity.Key).X = entity.Value.bias;
                ECSManager.GetComponent<SigmoidComponent>(entity.Key).X = entity.Value.p;
                ECSManager.GetComponent<InputLayerComponent>(entity.Key).layer = entity.Value.GetInputLayer();
                HiddenLayerComponent hiddenLayerComponent = ECSManager.GetComponent<HiddenLayerComponent>(entity.Key);
                hiddenLayerComponent.hiddenLayers = entity.Value.GetHiddenLayers();
                hiddenLayerComponent.SetHighestLayerSize();
                ECSManager.GetComponent<OutputLayerComponent>(entity.Key).layer = entity.Value.GetOutputLayer();
                ECSManager.GetComponent<OutputComponent>(entity.Key).output = entity.Value.outputs;
                ECSManager.GetComponent<InputComponent>(entity.Key).inputs = entity.Value.inputs;
            }

            currentTurn = 0;
        }
    }
}