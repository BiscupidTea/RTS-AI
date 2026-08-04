using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class ShelterSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, AlarmComponent> alarmComponents;

		private ConcurrentDictionary<uint, ShelterComponent> shelterComponents;
		private ConcurrentDictionary<uint, VoronoiRequestComponent> voronoiRequestComponents;
		private ConcurrentDictionary<uint, JobComponent> jobComponents;
		private ConcurrentDictionary<uint, CaravanComponent> caravanComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			alarmComponents = EcsManager.GetComponents<AlarmComponent>();

			shelterComponents = EcsManager.GetComponents<ShelterComponent>();
			voronoiRequestComponents = EcsManager.GetComponents<VoronoiRequestComponent>();
			jobComponents = EcsManager.GetComponents<JobComponent>();
			caravanComponents = EcsManager.GetComponents<CaravanComponent>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			bool alarmActive = false;

			foreach (KeyValuePair<uint, AlarmComponent> pair in alarmComponents)
			{
				if (!pair.Value.Active)
				{
					continue;
				}

				alarmActive = true;
				break;
			}

			if (!alarmActive)
			{
				return;
			}

			Parallel.ForEach(shelterComponents, pair =>
			{
				uint entity = pair.Key;
				ShelterComponent shelter = pair.Value;

				if (shelter.IsSheltered)
				{
					return;
				}

				VoronoiRequestComponent request() => voronoiRequestComponents[entity];
				FSMComponent fsm() => fsmComponents[entity];
				JobComponent job() => jobComponents[entity];

				if (fsm().currentBehaviour == Behaviours.Broken)
				{
					return;
				}

				if (job().CurrentAction == JobType.Refuge)
				{
					return;
				}

				if (caravanComponents.TryGetValue(entity, out CaravanComponent caravan))
				{
					caravan.PreviousJob = job().CurrentAction;
				}

				request().Group = VoronoiGroup.Shelter;
				job().CurrentAction = JobType.Refuge;
				fsm().transitionTransitionsFlag = TransitionsFlags.ToSearch;

				//Log.LogMessage($"Entity: {entity} going to shelter");
			});
		}

		public override void PostExecute(float deltaTime)
		{
			alarmComponents = null;

			shelterComponents = null;
			voronoiRequestComponents = null;
			jobComponents = null;
			caravanComponents = null;

			fsmComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}