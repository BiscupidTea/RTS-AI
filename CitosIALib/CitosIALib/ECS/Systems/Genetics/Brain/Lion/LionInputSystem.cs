using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class LionInputSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralInputComponent> inputComponents;
		private ConcurrentDictionary<uint, LionSenseComponent> lionSenseComponents;
		
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;


		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();

			brainComponents = EcsManager.GetComponents<BrainComponent>();
			inputComponents = EcsManager.GetComponents<NeuralInputComponent>();
			lionSenseComponents = EcsManager.GetComponents<LionSenseComponent>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityThinkingComponents, pair =>
			{
				uint entity = pair.Key;
				EntityThinkingComponent entityThinkingComponent = pair.Value;

				if (entityTypeComponents.TryGetValue(entity, out EntityTypeComponent type))
				{
					if (type.EntityType != EntityType.Lion)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (brainComponents.TryGetValue(entityThinkingComponent.Brains[(int)BrainType.FSM], out BrainComponent fsmBrain))
				{
					if (fsmBrain.Type != BrainType.FSM)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (!inputComponents.TryGetValue(fsmBrain.EntityOwnerID, out NeuralInputComponent fsmBrainInput))
				{
					return;
				}
				
				if (!lionSenseComponents.TryGetValue(entity, out LionSenseComponent sense))
					return;

				fsmBrainInput.Values[0] = sense.NearestRabbit;
				fsmBrainInput.Values[1] = sense.NearestCaravan;
			});
		}

		

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			brainComponents = null;
			inputComponents = null;
			entityTypeComponents = null;
		}

		public override void Dispose() { }
	}
}