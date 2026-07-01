using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Pathfinding;

namespace CitosIALib.Tools
{
	public static class EcsEntityComponent
	{
		public static EntityDependencyComponent CreateDependency(uint parentEntity, bool destroyWithParent)
		{
			EntityDependencyComponent dependency = new EntityDependencyComponent();
			dependency.ParentEntityId = parentEntity;
			dependency.DestroyWithParent = destroyWithParent;
			return dependency;
		}

		#region Position

		public static PositionComponent<CoordinateType> Position(NodeCoordinateComponent<CoordinateType> node)
		{
			PositionComponent<CoordinateType> position = new PositionComponent<CoordinateType>();
			position.Position = node.Coordinate;
			return position;
		}

		public static MovementComponent<CoordinateType> Movement(float speed)
		{
			MovementComponent<CoordinateType> movement = new MovementComponent<CoordinateType>();
			movement.Speed = speed;
			return movement;
		}

		public static FlockingComponent<CoordinateType> Flocking(float neighborRadius, float maxOffset, float separationWeight,
			float cohesionWeight, float alignmentWeight, float directionWeight)
		{
			FlockingComponent<CoordinateType> flocking = new FlockingComponent<CoordinateType>();

			flocking.NeighborRadius = neighborRadius;
			flocking.MaxOffset = maxOffset;

			flocking.SeparationWeight = separationWeight;
			flocking.CohesionWeight = cohesionWeight;
			flocking.AlignmentWeight = alignmentWeight;
			flocking.DirectionWeight = directionWeight;

			return flocking;
		}

		#endregion

		#region Unique

		public static FSMComponent Fsm(Behaviours initialBehaviour)
		{
			FSMComponent fsm = new FSMComponent();
			fsm.currentBehaviour = initialBehaviour;
			return fsm;
		}

		public static EntityTypeComponent EntityType(EntityType entityType)
		{
			EntityTypeComponent typeComponent = new EntityTypeComponent();
			typeComponent.EntityType = entityType;
			return typeComponent;
		}

		#endregion

		#region Pathfinding/Voronoi

		public static PathfindingComponent Pathfinding(TraversalType traversalType)
		{
			PathfindingComponent path = new PathfindingComponent();
			path.TraversalType = traversalType;
			return path;
		}

		public static VoronoiRequestComponent VoronoiRequest(TraversalType traversalType, VoronoiGroup group)
		{
			VoronoiRequestComponent request = new VoronoiRequestComponent();
			request.TraversalType = traversalType;
			request.Group = group;
			return request;
		}

		#endregion

		#region Inventory

		public static TransferResourcesComponent Transfer(uint entity, uint townCenter)
		{
			TransferResourcesComponent transfer = new TransferResourcesComponent();
			transfer.SourceInventoryEntity = entity;
			transfer.TargetInventoryEntity = townCenter;
			transfer.TransferAll = true;
			transfer.ResourceType = ResourceType.None;
			return transfer;
		}

		public static InventoryComponent Inventory(int wood, int gold, int food, int maxWood, int maxGold, int maxFood)
		{
			InventoryComponent inventory = new InventoryComponent();
			inventory.Wood = wood;
			inventory.Gold = gold;
			inventory.Food = food;
			inventory.MaxWood = maxWood;
			inventory.MaxGold = maxGold;
			inventory.MaxFood = maxFood;
			return inventory;
		}

		#endregion

		#region Jobs

		public static JobComponent Job(uint townCenter, JobType profession)
		{
			JobComponent job = new JobComponent();
			job.Profession = profession;
			job.CurrentAction = profession;
			job.TownCenter = townCenter;
			return job;
		}

		public static GatherComponent Gather()
		{
			GatherComponent gather = new GatherComponent();
			gather.TargetResourceEntity = 0;
			gather.ReservedSlotNode = 0;
			gather.GatherTimer = 0f;
			gather.GatheredSinceLastMeal = 0;
			return gather;
		}

		public static CaravanComponent Caravan()
		{
			CaravanComponent caravan = new CaravanComponent();
			caravan.CurrentRequestEntity = 0;
			caravan.PreviousJob = JobType.None;
			return caravan;
		}

		public static BuilderComponent Builder(float buildingTime)
		{
			BuilderComponent builderComponent = new BuilderComponent();
			builderComponent.TargetConstructionSite = 0;
			builderComponent.ProgressTimer = 0;
			builderComponent.TimePerPercent = buildingTime;
			return builderComponent;
		}

		#endregion

		#region Resources/Buildings

		public static VoronoiSeedComponent Seed(VoronoiGroup group, bool enabled)
		{
			VoronoiSeedComponent seed = new VoronoiSeedComponent();
			seed.Group = group;
			seed.Enabled = enabled;

			return seed;
		}

		public static ResourceAmountComponent ResourceAmount(bool infinite, int currentAmount)
		{
			ResourceAmountComponent amount = new ResourceAmountComponent();
			amount.Infinite = infinite;
			amount.CurrentAmount = currentAmount;
			return amount;
		}

		public static ResourceSourceComponent ResourceSource(ReservationSlot[] slots)
		{
			ResourceSourceComponent resource = new ResourceSourceComponent();
			resource.Slots = slots;
			return resource;
		}

		public static ConstructionSiteComponent ConstructionSite(ReservationSlot[] slots)
		{
			ConstructionSiteComponent component = new ConstructionSiteComponent();
			component.Slots = slots;
			return component;
		}

		public static ReservationSlot[] Slots(List<ReservationSlot> slots)
		{
			return slots.ToArray();
		}

		public static ConstructionProgressComponent ConstructionProgress(int requiredWood, int requiredGold)
		{
			ConstructionProgressComponent progress = new ConstructionProgressComponent();

			progress.RequiredWood = requiredWood;
			progress.RequiredGold = requiredGold;

			progress.ConsumedWood = 0;
			progress.ConsumedGold = 0;

			progress.ProgressPercent = 0;
			progress.Completed = false;

			return progress;
		}

		public static ShelterComponent Shelter()
		{
			ShelterComponent shelterComponent = new ShelterComponent();
			shelterComponent.IsSheltered = false;
			return shelterComponent;
		}

		#endregion
	}
}