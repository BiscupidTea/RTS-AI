using System.Collections.Concurrent;
using System.Collections.Generic;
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

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			rabbitSenseComponents = EcsManager.GetComponents<RabbitSenseComponent>();
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			inputComponents = EcsManager.GetComponents<NeuralInputComponent>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();

			foreach (KeyValuePair<uint, EntityThinkingComponent> pair in entityThinkingComponents)
			{
				uint entity = pair.Key;

				if (!entityTypeComponents.TryGetValue(entity, out EntityTypeComponent type) ||
				    type.EntityType != EntityType.Rabbit)
				{
					continue;
				}

				if (!brainComponents.TryGetValue(pair.Value.Brains[(int)BrainType.FSM], out BrainComponent fsmBrain) ||
				    fsmBrain.Type != BrainType.FSM)
				{
					continue;
				}

				if (!inputComponents.ContainsKey(fsmBrain.EntityOwnerID))
				{
					continue;
				}

				if (!brainComponents.TryGetValue(pair.Value.Brains[(int)BrainType.Escape], out BrainComponent escapeBrain) ||
				    escapeBrain.Type != BrainType.Escape)
				{
					continue;
				}

				if (!inputComponents.ContainsKey(escapeBrain.EntityOwnerID))
				{
					continue;
				}

				if (!rabbitSenseComponents.ContainsKey(entity))
				{
					continue;
				}

				entityExecute.Add(entity);
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityExecute, pair =>
			{
				uint Entity() => pair;

				EntityThinkingComponent Thinking() => entityThinkingComponents[Entity()];
				RabbitSenseComponent Sense() => rabbitSenseComponents[Entity()];

				BrainComponent FsmBrain() => brainComponents[Thinking().Brains[(int)BrainType.FSM]];
				BrainComponent EscapeBrain() => brainComponents[Thinking().Brains[(int)BrainType.Escape]];

				NeuralInputComponent FsmInput() => inputComponents[FsmBrain().EntityOwnerID];
				NeuralInputComponent EscapeInput() => inputComponents[EscapeBrain().EntityOwnerID];

				FsmInput().Values[0] = Sense().NearestDeadTree;
				FsmInput().Values[1] = Sense().NearestLion;

				EscapeInput().Values[0] = Sense().DirectionX;
				EscapeInput().Values[1] = Sense().DirectionY;
				EscapeInput().Values[2] = Sense().NearestDeadTree;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			rabbitSenseComponents = null;
			brainComponents = null;
			inputComponents = null;
			entityTypeComponents = null;

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			entityThinkingComponents = null;
			rabbitSenseComponents = null;
			brainComponents = null;
			inputComponents = null;
			entityTypeComponents = null;

			entityExecute = null;
		}
	}
}