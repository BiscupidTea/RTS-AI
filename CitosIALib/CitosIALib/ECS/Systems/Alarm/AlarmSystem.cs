using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class AlarmSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, AlarmComponent> alarmComponents;

		private ConcurrentDictionary<uint, ShelterComponent> shelterComponents;

		private ConcurrentDictionary<uint, CaravanComponent> caravanComponents;
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, VoronoiRequestComponent> voronoiRequestComponents;

		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			alarmComponents = EcsManager.GetComponents<AlarmComponent>();

			shelterComponents = EcsManager.GetComponents<ShelterComponent>();

			caravanComponents = EcsManager.GetComponents<CaravanComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			voronoiRequestComponents = EcsManager.GetComponents<VoronoiRequestComponent>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, AlarmComponent> pair in alarmComponents)
			{
				AlarmComponent alarm = pair.Value;

				if (!alarm.Active)
				{
					continue;
				}

				if (!alarm.UnitsCollected)
				{
					// alarm.TotalUnits = shelterComponents.Count;
					// alarm.ShelteredUnits = 0;
					alarm.UnitsCollected = true;

					Log.LogMessage($"Alarm started. Units: {alarm.TotalUnits}");
				}

				UpdateShelteredUnits(alarm);
				UpdateAlarmTimer(alarm, deltaTime);
			}
		}

		private void UpdateShelteredUnits(AlarmComponent alarm)
		{
			foreach (KeyValuePair<uint, ShelterComponent> pair in shelterComponents)
			{
				uint entity = pair.Key;
				ShelterComponent shelter = pair.Value;

				if (shelter.IsSheltered)
				{
					continue;
				}

				MovementComponent<CoordinateType> movement() => movementComponents[entity];
				PositionComponent<CoordinateType> entityPosition() => positionComponents[entity];

				if (!positionComponents.TryGetValue(movement().TargetId, out PositionComponent<CoordinateType> shelterPosition))
				{
					continue;
				}
				
				if (entityPosition().Position.DistanceTo(shelterPosition.Position) > 1f)
				{
					continue;
				}

				shelter.IsSheltered = true;
				alarm.ShelteredUnits++;

				//Log.LogMessage($"Sheltered: {alarm.ShelteredUnits}/{alarm.TotalUnits}");
			}
		}

		private void UpdateAlarmTimer(AlarmComponent alarm, float deltaTime)
		{

			if (alarm.UnitsCollected)
			{
				alarm.CurrentShelteredTimer += deltaTime;
			}
			else
			{
				alarm.CurrentShelteredTimer = 0f;
			}

			if (alarm.CurrentShelteredTimer < alarm.ShelteredTime)
			{
				return;
			}

			DisableAlarm(alarm);
		}

		private void DisableAlarm(AlarmComponent alarm)
		{
			Log.LogMessage("Disable Alarm");

			alarm.Active = false;
			alarm.CurrentShelteredTimer = 0f;
			alarm.TotalUnits = 0;
			alarm.ShelteredUnits = 0;
			alarm.UnitsCollected = false;

			foreach (KeyValuePair<uint, ShelterComponent> pair in shelterComponents)
			{
				uint entity = pair.Key;

				pair.Value.IsSheltered = false;

				VoronoiRequestComponent request() => voronoiRequestComponents[entity];
				FSMComponent fsm() => fsmComponents[entity];
				JobComponent job() => jobComponents[entity];

				if (fsm().currentBehaviour == Behaviours.Broken)
				{
					continue;
				}

				if (caravanComponents.TryGetValue(entity, out CaravanComponent caravan))
				{
					job().CurrentAction = caravan.CurrentRequestEntity != 0 ? caravan.PreviousJob : JobType.None;
				}
				else
				{
					job().CurrentAction = JobType.None;
				}

				request().Group = VoronoiGroup.None;
				fsm().transitionTransitionsFlag = TransitionsFlags.ToIdle;
			}
		}

		public override void PostExecute(float deltaTime)
		{
			alarmComponents = null;

			shelterComponents = null;

			caravanComponents = null;
			jobComponents = null;
			voronoiRequestComponents = null;

			fsmComponents = null;

			movementComponents = null;
			positionComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}