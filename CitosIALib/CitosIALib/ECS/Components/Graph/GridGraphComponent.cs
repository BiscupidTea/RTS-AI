namespace CitosIALib.ECS.Components
{
	public sealed class GridGraphComponent : ECSComponent
	{
		public int Width;
		public int Height;
		
		public float NodeGap;

		public uint[] Nodes;
	}
}