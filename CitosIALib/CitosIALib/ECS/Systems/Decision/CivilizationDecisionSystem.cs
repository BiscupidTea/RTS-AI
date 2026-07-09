using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Factories;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class CivilizationDecisionSystem : ECSSystem
	{
		private const int MAX_VILLAGERS = 10;
		private const int MAX_BUILDERS = 2;
		private const int MAX_CARAVANS = 2;
		private const int MAX_CONSTRUCTION_SITES = 5;
		private const float DECISION_TIME = 5f;

		private RandomService random => ServiceProvider.Instance.GetService<RandomService>();

		private ConcurrentDictionary<uint, TownCenterComponent> townCenterComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, SimulationComponent> simulationComponents;

		private uint graphEntity;

		private ConcurrentBag<uint> townCentersToExecute;

		public override void Initialize()
		{
			townCentersToExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			townCenterComponents = EcsManager.GetComponents<TownCenterComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			simulationComponents = EcsManager.GetComponents<SimulationComponent>();

			foreach (KeyValuePair<uint, SimulationComponent> pair in simulationComponents)
			{
				graphEntity = pair.Value.GraphEntity;
				break;
			}

			foreach (KeyValuePair<uint, TownCenterComponent> townCenterComponent in townCenterComponents)
			{
				townCenterComponent.Value.DecisionCooldown -= deltaTime;

				if (townCenterComponent.Value.DecisionCooldown <= 0f)
				{
					townCentersToExecute.Add(townCenterComponent.Key);
				}
			}
		}

		public override void Execute(float deltaTime)
		{
			foreach (uint townCenterEntity in townCentersToExecute)
			{
				TownCenterComponent townCenter = townCenterComponents[townCenterEntity];
				InventoryComponent inventory = inventoryComponents[townCenterEntity];
				PositionComponent<CoordinateType> position = positionComponents[townCenterEntity];

				townCenter.DecisionCooldown = DECISION_TIME;

				int positionX = (int)position.Position.X;
				int positionY = (int)position.Position.Y;

				if (townCenter.CreatedVillagers < MAX_VILLAGERS)
				{
					if (UnitCreationValue.TryConsumeResources(EntityType.Villager, inventory))
					{
						CreateVillagerByPattern(townCenter, townCenterEntity, positionX, positionY);
						return;
					}
				}
				
				if (townCenter.CreatedTowers < MAX_CONSTRUCTION_SITES)
				{
					if (UnitCreationValue.TryConsumeResources(EntityType.ConstructionSite, inventory))
					{
						CreateConstructionSites();
						townCenter.CreatedTowers++;
					}
				}

				if (townCenter.CreatedBuilders < MAX_BUILDERS)
				{
					if (UnitCreationValue.TryConsumeResources(EntityType.Builder, inventory))
					{
						EntityFactory.CreateBuilder(EcsManager, graphEntity, positionX, positionY, townCenterEntity);
						return;
					}
				}

				if (townCenter.CreatedCaravans < MAX_CARAVANS)
				{
					if (UnitCreationValue.TryConsumeResources(EntityType.Caravan, inventory))
					{
						EntityFactory.CreateCaravan(EcsManager, graphEntity, positionX, positionY, townCenterEntity);
						return;
					}
				}
			}
		}

		public override void PostExecute(float deltaTime)
		{
			townCenterComponents = null;
			inventoryComponents = null;
			positionComponents = null;
			simulationComponents = null;
			graphEntity = 0;

			townCentersToExecute.Clear();
		}

		public override void Dispose()
		{
			townCenterComponents = null;
			inventoryComponents = null;
			positionComponents = null;
			simulationComponents = null;
			townCentersToExecute = null;
		}

		private void CreateVillagerByPattern(TownCenterComponent townCenter, uint townCenterEntity, int spawnX, int spawnY)
		{
			int index = townCenter.AssignedVillagers % 5;

			if (index < 2)
			{
				EntityFactory.CreateVillager(EcsManager, graphEntity, spawnX, spawnY, townCenterEntity, JobType.ChopWood, VoronoiGroup.Wood);
			}
			else if (index < 4)
			{
				EntityFactory.CreateVillager(EcsManager, graphEntity, spawnX, spawnY, townCenterEntity, JobType.MineGold, VoronoiGroup.Gold);
			}
			else
			{
				EntityFactory.CreateVillager(EcsManager, graphEntity, spawnX, spawnY, townCenterEntity, JobType.Fish, VoronoiGroup.Food);
			}

			townCenter.AssignedVillagers++;
		}

		private void CreateConstructionSites()
		{
			GridGraphComponent graph = EcsManager.GetComponent<GridGraphComponent>(graphEntity);

			int totalNodes = graph.Width * graph.Height;

			for (int attempt = 0; attempt < 100; attempt++)
			{
				int index = random.Random.Next(0, totalNodes);

				int x = index % graph.Width;
				int y = index / graph.Width;

				if (!GraphUtility.TryGetNode(graph, x, y, out uint node))
				{
					continue;
				}

				NodeTypeComponent nodeType = EcsManager.GetComponent<NodeTypeComponent>(node);

				if (nodeType.NodeType == NodeType.Lagoon)
				{
					continue;
				}

				if (ResourceUtility.HasBlockingEntityAtPosition(EcsManager, x, y))
				{
					continue;
				}

				BuildingFactory.CreateConstructionSite(EcsManager, graphEntity, x, y);
				return;
			}
		}
	}
}