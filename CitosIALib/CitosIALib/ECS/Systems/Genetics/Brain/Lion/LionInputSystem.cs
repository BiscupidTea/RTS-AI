using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class LionInputSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralInputComponent> inputComponents;
		private ConcurrentDictionary<uint, LionSenseComponent> lionSenseComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();

			brainComponents = EcsManager.GetComponents<BrainComponent>();
			inputComponents = EcsManager.GetComponents<NeuralInputComponent>();
			lionSenseComponents = EcsManager.GetComponents<LionSenseComponent>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();

			foreach (KeyValuePair<uint, EntityThinkingComponent> pair in entityThinkingComponents)
			{
				uint entity = pair.Key;

				if (!entityTypeComponents.TryGetValue(entity, out EntityTypeComponent type) ||
				    type.EntityType != EntityType.Lion)
				{
					continue;
				}

				if (!brainComponents.TryGetValue(pair.Value.Brains[(int)BrainType.FSM], out BrainComponent brain) ||
				    brain.Type != BrainType.FSM)
				{
					continue;
				}

				if (!inputComponents.ContainsKey(brain.EntityOwnerID) ||
				    !lionSenseComponents.ContainsKey(entity))
				{
					continue;
				}

				entityExecute.Add(entity);
			}
		}

		public override void Execute(float deltaTime)
		{
			
			//TODO: Pasar limite de maximo trheats
			Parallel.ForEach(entityExecute, pair =>
			{
				uint Entity() => pair;
				
				EntityThinkingComponent Thinking() => entityThinkingComponents[Entity()];
				BrainComponent Brain() => brainComponents[Thinking().Brains[(int)BrainType.FSM]];
				NeuralInputComponent Input() => inputComponents[Brain().EntityOwnerID];
				LionSenseComponent Sense() => lionSenseComponents[Entity()];

				Input().Values[0] = Sense().NearestRabbit;
				Input().Values[1] = Sense().NearestCaravan;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			brainComponents = null;
			inputComponents = null;
			lionSenseComponents = null;
			entityTypeComponents = null;

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			entityThinkingComponents = null;
			brainComponents = null;
			inputComponents = null;
			lionSenseComponents = null;
			entityTypeComponents = null;

			entityExecute = null;
		}
	}
}