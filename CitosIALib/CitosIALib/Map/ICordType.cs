public interface ICoordType<T, TCoord>
	where TCoord : ICoordType<T, TCoord>
{
	void Init(params T[] parameter);
	T[] GetXY();
	float DistanceTo(TCoord other);
	TCoord Add(TCoord other);
	TCoord Subtract(TCoord other);
	TCoord Multiply(float value);
	TCoord Normalize();
}