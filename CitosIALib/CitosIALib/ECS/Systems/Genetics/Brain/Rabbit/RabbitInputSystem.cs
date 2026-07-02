using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitInputSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;
		private ConcurrentDictionary<uint, RabbitSenseComponent> rabbitSenseComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralInputComponent> inputComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			rabbitSenseComponents = EcsManager.GetComponents<RabbitSenseComponent>();
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			inputComponents = EcsManager.GetComponents<NeuralInputComponent>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityThinkingComponents, pair =>
			{
				uint entity = pair.Key;

				if (!entityTypeComponents.TryGetValue(entity, out EntityTypeComponent type))
				{
					return;
				}

				if (type.EntityType != EntityType.Rabbit)
				{
					return;
				}

				if (!brainComponents.TryGetValue(pair.Value.Brains[(int)BrainType.FSM], out BrainComponent fsmBrain))
				{
					return;
				}

				if (!inputComponents.TryGetValue(fsmBrain.EntityOwnerID, out NeuralInputComponent fsmInput))
				{
					return;
				}

				if (!brainComponents.TryGetValue(pair.Value.Brains[(int)BrainType.Escape], out BrainComponent escapeBrain))
				{
					return;
				}

				if (!inputComponents.TryGetValue(escapeBrain.EntityOwnerID, out NeuralInputComponent escapeInput))
				{
					return;
				}

				if (!rabbitSenseComponents.TryGetValue(entity, out RabbitSenseComponent sense))
				{
					return;
				}

				fsmInput.Values[0] = sense.NearestDeadTree;
				fsmInput.Values[1] = sense.NearestLion;

				escapeInput.Values[0] = sense.DirectionX;
				escapeInput.Values[1] = sense.DirectionY;
				escapeInput.Values[2] = sense.NearestDeadTree;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			rabbitSenseComponents = null;
			brainComponents = null;
			inputComponents = null;
			entityTypeComponents = null;
		}

		public override void Dispose() { }
	}
}