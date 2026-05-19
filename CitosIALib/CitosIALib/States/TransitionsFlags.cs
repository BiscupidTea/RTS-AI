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
		ToDepositResources,
		ToBuild,
		ToEat,
		ToDeath,
		ToCorpse,
	}
}