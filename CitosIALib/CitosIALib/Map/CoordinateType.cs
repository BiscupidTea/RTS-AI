using System.Numerics;

public class CoordinateType : ICoordType<float>, IEquatable<CoordinateType>
{
	private Vector2 coordinate;

	public void Init(params float[] parameter)
	{
		coordinate = new Vector2(parameter[0], parameter[1]);
	}

	public float[] GetXY()
	{
		float[] result = new float[2];
		result[0] = coordinate.X;
		result[1] = coordinate.Y;
		return result;
	}

	public float DistanceTo(float[] coordinates)
	{
		Vector2 other = new Vector2(coordinates[0], coordinates[1]);
		return Vector2.Distance(coordinate, other);
	}

	public bool Equals(CoordinateType other)
	{
		if (other == null)
		{
			return false;
		}

		return coordinate.X == other.coordinate.X &&
		       coordinate.Y == other.coordinate.Y;
	}

	public override bool Equals(object obj)
	{
		CoordinateType other = obj as CoordinateType;
		if (other == null)
		{
			return false;
		}

		return Equals(other);
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(coordinate.X, coordinate.Y);
	}
}