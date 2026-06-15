using System;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;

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
			Parallel.ForEach(fsmComponents, pair =>
			{
				FSMComponent fsm = pair.Value;

				switch (fsm.transitionTransitionsFlag)
				{
					case TransitionsFlags.None:
						break;
					case TransitionsFlags.ToIdle:
						fsm.currentBehaviour = Behaviours.Idle;
						break;
					case TransitionsFlags.ToSearch:
						fsm.currentBehaviour = Behaviours.Search;
						break;
					case TransitionsFlags.ToReserve:
						fsm.currentBehaviour = Behaviours.Reserve;
						break;
					case TransitionsFlags.ToPathing:
						fsm.currentBehaviour = Behaviours.Pathing;
						break;
					case TransitionsFlags.ToMove:
						fsm.currentBehaviour = Behaviours.Move;
						break;
					case TransitionsFlags.ToCollectResources:
						fsm.currentBehaviour = Behaviours.CollectResources;
						break;
					case TransitionsFlags.ToTransferResources:
						fsm.currentBehaviour = Behaviours.TransferResources;
						break;
					case TransitionsFlags.ToBuild:
						fsm.currentBehaviour = Behaviours.Build;
						break;
					case TransitionsFlags.ToStrike:
						fsm.currentBehaviour = Behaviours.Strike;
						break;
					case TransitionsFlags.ToDeath:
						fsm.currentBehaviour = Behaviours.Death;
						break;
					case TransitionsFlags.ToCorpse:
						fsm.currentBehaviour = Behaviours.Corpse;
						break;
					case TransitionsFlags.ToEat:
						fsm.currentBehaviour = Behaviours.Eat;
						break;
					case TransitionsFlags.ToEscape:
						fsm.currentBehaviour = Behaviours.Escape;
						break;
					case TransitionsFlags.ToHunt:
						fsm.currentBehaviour = Behaviours.Hunt;
						break;
					default:
						throw new ArgumentOutOfRangeException();
				}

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