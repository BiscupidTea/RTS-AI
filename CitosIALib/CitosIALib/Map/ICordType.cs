public interface ICoordType<T, TCoord>
	where TCoord : ICoordType<T, TCoord>
{
	T X { get; }
	T Y { get; }

	void Set(T x, T y);
	
	float DistanceTo(TCoord other);
	TCoord Add(TCoord other);
	TCoord Subtract(TCoord other);
	TCoord Multiply(float value);
	TCoord Normalize();
}