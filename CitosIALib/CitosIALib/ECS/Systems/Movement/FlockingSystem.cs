using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class FlockingSystem<CoordType> : ECSSystem
		where CoordType : ICoordType<float, CoordType>
	{
		private ConcurrentDictionary<uint, PositionComponent<CoordType>> positionComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordType>> movementComponents;
		private ConcurrentDictionary<uint, FlockingComponent<CoordType>> flockingComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordType>>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordType>>();
			flockingComponents = EcsManager.GetComponents<FlockingComponent<CoordType>>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(flockingComponents, pair =>
			{
				uint entity = pair.Key;
				FlockingComponent<CoordType> flocking = pair.Value;

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordType> position))
				{
					return;
				}

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordType> movement))
				{
					return;
				}

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Move)
				{
					flocking.Offset = default;
					return;
				}

				CoordType separation = default;
				int neighborCount = 0;

				foreach (KeyValuePair<uint, FlockingComponent<CoordType>> otherPair in flockingComponents)
				{
					uint otherEntity = otherPair.Key;

					if (otherEntity == entity)
					{
						continue;
					}

					if (!positionComponents.TryGetValue(otherEntity, out PositionComponent<CoordType> otherPosition))
					{
						continue;
					}

					float distance = position.Position.DistanceTo(otherPosition.Position);

					if (distance > flocking.NeighborRadius)
					{
						continue;
					}

					if (distance <= 0.001f)
					{
						continue;
					}

					CoordType away = position.Position.Subtract(otherPosition.Position).Normalize().Multiply(1f / distance);

					if (neighborCount == 0)
					{
						separation = away;
					}
					else
					{
						separation = separation.Add(away);
					}

					neighborCount++;
				}

				if (neighborCount == 0)
				{
					flocking.Offset = default;
					return;
				}

				separation = separation.Multiply(1f / neighborCount).Normalize().Multiply(flocking.SeparationWeight);
				float length = separation.DistanceTo(default);

				if (length > flocking.MaxOffset)
				{
					separation = separation.Normalize().Multiply(flocking.MaxOffset);
				}

				flocking.Offset = separation;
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
		}
	}
}