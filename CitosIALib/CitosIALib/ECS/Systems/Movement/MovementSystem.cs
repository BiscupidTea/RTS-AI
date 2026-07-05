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

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			flockingComponents = EcsManager.GetComponents<FlockingComponent<CoordType>>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(movementComponents, pair =>
			{
				uint entity = pair.Key;

				MovementComponent<CoordType> move() => movementComponents[entity];
				PositionComponent<CoordType> position() => positionComponents[entity];
				FSMComponent fsm() => fsmComponents[entity];

				if (fsm().currentBehaviour != Behaviours.Move || fsm().transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (move().Path == null || move().Path.Count == 0 || move().CurrentPathIndex >= move().Path.Count)
				{
					fsm().transitionTransitionsFlag = TransitionsFlags.ToIdle;
					return;
				}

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
		}

		public override void Dispose()
		{
			positionComponents = null;
			movementComponents = null;
			flockingComponents = null;
			fsmComponents = null;
		}
	}
}