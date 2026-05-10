using System;
using System.Collections.Generic;
using CitosIALib.Tools;

namespace CitosIALib.Pathfinding
{
	public class RuleMaps<NodeT, CoordType> : IService
		where NodeT : INode<CoordType, NodeT>
		where CoordType : IEquatable<CoordType>, ICoordType<float, CoordType>, new()
	{
		public bool IsPersistance => false;
		
		public readonly Dictionary<TraversalType, ITraversalRules<NodeT>> Maps = new Dictionary<TraversalType, ITraversalRules<NodeT>>
		{
			[TraversalType.Villager] = new VillagerRules<NodeT>(),
			[TraversalType.Builder] = new BuilderRules<NodeT>(),
			[TraversalType.Caravan] = new CaravanRules<NodeT>(),
			[TraversalType.Rabbit] = new RabbitRules<NodeT>()
		};
	}
}