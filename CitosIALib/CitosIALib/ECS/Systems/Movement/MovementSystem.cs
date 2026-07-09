using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public class MovementSystem<CoordType> : ECSSystem
		where CoordType : ICoordType<float, CoordType>
	{
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, FlockingComponent<CoordType>> flockingComponents;

		private const float OBJECTIVE_TOLERANCE = 0.5f;
		private ConcurrentBag<uint> entitiesExecute;

		public override void Initialize()
		{
			entitiesExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			flockingComponents = EcsManager.GetComponents<FlockingComponent<CoordType>>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			entitiesExecute = new ConcurrentBag<uint>();

			foreach (KeyValuePair<uint, MovementComponent<CoordType>> pair in movementComponents)
			{
				uint entity = pair.Key;
				FSMComponent fsm = fsmComponents[entity];

				if (fsm.currentBehaviour != Behaviours.Move || fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				MovementComponent<CoordType> movement = pair.Value;

				if (movement.Path == null || movement.Path.Count == 0 || movement.CurrentPathIndex >= movement.Path.Count)
				{
					continue;
				}

				entitiesExecute.Add(entity);
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entitiesExecute, entity =>
			{
				MovementComponent<CoordType> move() => movementComponents[entity];
				PositionComponent<CoordType> position() => positionComponents[entity];

				CoordType target = move().Path[move().CurrentPathIndex];

				if (flockingComponents.TryGetValue(entity, out FlockingComponent<CoordType> flocking))
				{
					target = target.Add(flocking.Offset);
				}

				CoordType direction = target.Subtract(position().Position);

				float distance = position().Position.DistanceTo(target);

				if (distance <= OBJECTIVE_TOLERANCE)
				{
					position().Position = target;
					move().CurrentPathIndex++;

					if (move().CurrentPathIndex >= move().Path.Count)
					{
						move().Path = null;
						move().CurrentPathIndex = 0;

						fsmComponents[entity].transitionTransitionsFlag = TransitionsFlags.ToIdle;
					}

					return;
				}

				CoordType step = direction.Normalize().Multiply(move().Speed * deltaTime);

				position().Position = position().Position.Add(step);
			});
		}

		public override void PostExecute(float deltaTime)
		{
			positionComponents = null;
			movementComponents = null;
			flockingComponents = null;
			fsmComponents = null;
			entitiesExecute.Clear();
		}

		public override void Dispose()
		{
			positionComponents = null;
			movementComponents = null;
			flockingComponents = null;
			fsmComponents = null;
			entitiesExecute = null;
		}
	}
}