namespace CitosIALib.Agents
{
	public enum TransitionsFlags
	{
		None,
		
		ToIdle,
		
		ToSearch,
		ToReserve,
		ToPathing,
		ToMove,
		
		ToCollectResources,
		ToTransferResources,
		ToBuild,
		ToStrike,

		ToEat,
		ToEscape,
		ToHunt,

		ToDeath,
		ToCorpse,
	}
}