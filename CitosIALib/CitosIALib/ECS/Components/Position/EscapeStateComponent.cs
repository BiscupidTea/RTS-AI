namespace CitosIALib.ECS.Components
{
	public sealed class EscapeStateComponent<CoordinateType> : ECSComponent
	{
		public float PreviousThreat;
		public CoordinateType PreviousPosition;
		public bool PendingEvaluation;
	}
}