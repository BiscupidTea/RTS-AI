using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class AlarmRequestSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, AlarmComponent> alarmComponents;
		private ConcurrentDictionary<uint, AlarmTriggerComponent> alarmRequestComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			alarmComponents = EcsManager.GetComponents<AlarmComponent>();
			alarmRequestComponents = EcsManager.GetComponents<AlarmTriggerComponent>();
		}

		public override void Execute(float deltaTime)
		{
			if (alarmRequestComponents.Count == 0)
			{
				return;
			}

			foreach (KeyValuePair<uint, AlarmComponent> pair in alarmComponents)
			{
				AlarmComponent alarm = pair.Value;

				if (alarm.Active)
				{
					continue;
				}

				alarm.Active = true;
				alarm.CurrentShelteredTimer = 0f;
				alarm.TotalUnits = 0;
				alarm.ShelteredUnits = 0;
				alarm.UnitsCollected = false;
			}

			foreach (KeyValuePair<uint, AlarmTriggerComponent> pair in alarmRequestComponents)
			{
				EcsManager.RemoveComponent<AlarmTriggerComponent>(pair.Key);
			}
		}

		public override void PostExecute(float deltaTime)
		{
			alarmComponents = null;
			alarmRequestComponents = null;
		}

		public override void Dispose()
		{
			alarmComponents = null;
			alarmRequestComponents = null;
		}
	}
}