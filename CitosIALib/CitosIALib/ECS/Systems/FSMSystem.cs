using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public class FSMSystem : ECSSystem
	{
		public override void Initialize()
		{
		
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, FSMComponent> pair in fsmComponents)
			{
				FSMComponent fsm = pair.Value;

				switch (fsm.transitionTransitionsFlag)
				{
					case TransitionsFlags.None:
						break;
					case TransitionsFlags.ToIdle:
						fsm.currentBehaviour = Behaviours.Idle;
						Log.LogMessage("Transition to Idle");
						break;
					case TransitionsFlags.ToSearch:
						fsm.currentBehaviour = Behaviours.Search;
						Log.LogMessage("Transition to Search");
						break;
					case TransitionsFlags.ToReserve:
						fsm.currentBehaviour = Behaviours.Reserve;
						Log.LogMessage("Transition to Reserve");
						break;
					case TransitionsFlags.ToPathing:
						fsm.currentBehaviour = Behaviours.Pathing;
						Log.LogMessage("Transition to Pathing");
						break;
					case TransitionsFlags.ToMove:
						fsm.currentBehaviour = Behaviours.Move;
						Log.LogMessage("Transition to Move");
						break;
					case TransitionsFlags.ToCollectResources:
						fsm.currentBehaviour = Behaviours.CollectResources;
						Log.LogMessage("Transition to CollectResources");
						break;
					case TransitionsFlags.ToDepositResources:
						fsm.currentBehaviour = Behaviours.DepositResources;
						Log.LogMessage("Transition to DepositResources");
						break;
					case TransitionsFlags.ToBuild:
						fsm.currentBehaviour = Behaviours.Build;
						Log.LogMessage("Transition to Build");
						break;
					case TransitionsFlags.ToStrike:
						fsm.currentBehaviour = Behaviours.Strike;
						Log.LogMessage("Transition to Eat");
						break;
					case TransitionsFlags.ToDeath:
						fsm.currentBehaviour = Behaviours.Death;
						Log.LogMessage("Transition to Death");
						break;
					case TransitionsFlags.ToCorpse:
						fsm.currentBehaviour = Behaviours.Corpse;
						Log.LogMessage("Transition to Corpse");
						break;
					default:
						throw new ArgumentOutOfRangeException();
				}

				
				fsm.transitionTransitionsFlag = TransitionsFlags.None;
			}
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;
		}
	}
}