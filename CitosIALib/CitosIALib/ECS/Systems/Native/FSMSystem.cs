using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public class FSMSystem : ECSSystem
	{
		private Dictionary<TransitionsFlags, Behaviours> behavioursMap;

		public override void Initialize()
		{
			behavioursMap = new Dictionary<TransitionsFlags, Behaviours>();
			behavioursMap.Add(TransitionsFlags.ToIdle, Behaviours.Idle);
			behavioursMap.Add(TransitionsFlags.ToSearch, Behaviours.Search);
			behavioursMap.Add(TransitionsFlags.ToReserve, Behaviours.Reserve);
			behavioursMap.Add(TransitionsFlags.ToPathing, Behaviours.Pathing);
			behavioursMap.Add(TransitionsFlags.ToMove, Behaviours.Move);
			behavioursMap.Add(TransitionsFlags.ToCollectResources, Behaviours.CollectResources);
			behavioursMap.Add(TransitionsFlags.ToTransferResources, Behaviours.TransferResources);
			behavioursMap.Add(TransitionsFlags.ToBuild, Behaviours.Build);
			behavioursMap.Add(TransitionsFlags.ToStrike, Behaviours.Strike);
			behavioursMap.Add(TransitionsFlags.ToDeath, Behaviours.Death);
			behavioursMap.Add(TransitionsFlags.ToCorpse, Behaviours.Corpse);
			behavioursMap.Add(TransitionsFlags.ToEat, Behaviours.Eat);
			behavioursMap.Add(TransitionsFlags.ToEscape, Behaviours.Escape);
			behavioursMap.Add(TransitionsFlags.ToBroken, Behaviours.Broken);
		}

		public override void PreExecute(float deltaTime)
		{
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(fsmComponents, pair =>
			{
				FSMComponent fsm = pair.Value;
				
				if (fsm.transitionTransitionsFlag == TransitionsFlags.None)
				{
					return;
				}
				
				fsm.currentBehaviour = behavioursMap[fsm.transitionTransitionsFlag];
				fsm.transitionTransitionsFlag = TransitionsFlags.None;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			fsmComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}