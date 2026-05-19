using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public class MovementSystem<CoordType> : ECSSystem
		where CoordType : ICoordType<float, CoordType>
	{
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;

		private const float OBJECTIVE_TOLERANCE = 0.5f;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, MovementComponent<CoordType>> pair in movementComponents)
			{
				uint entity = pair.Key;
				MovementComponent<CoordType> move = pair.Value;

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> position))
				{
					continue;
				}

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					continue;
				}

				if (fsm.currentBehaviour != Behaviours.Move || fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				if (move.Path == null || move.Path.Count == 0 || move.CurrentPathIndex >= move.Path.Count)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
					continue;
				}


				CoordType target = move.Path[move.CurrentPathIndex];

				CoordType direction = target.Subtract(position.Position);
				float distance = position.Position.DistanceTo(target);

				if (distance <= OBJECTIVE_TOLERANCE)
				{
					position.Position = target;
					move.CurrentPathIndex++;
					continue;
				}

				CoordType step = direction.Normalize().Multiply(move.Speed * deltaTime);

				position.Position = position.Position.Add(step);
			}
		}

		public override void PostExecute(float deltaTime)
		{
			positionComponents = null;
			movementComponents = null;
			fsmComponents = null;
		}
	}
}