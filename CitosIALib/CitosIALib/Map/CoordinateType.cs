using System;
using System.Numerics;

namespace CitosIALib.Map
{

	public struct CoordinateType : ICoordType<float, CoordinateType>, IEquatable<CoordinateType>
	{
		private Vector2 coordinate;

		public float X => coordinate.X;
		public float Y => coordinate.Y;

		public void Set(float x, float y)
		{
			coordinate.X = x;
			coordinate.Y = y;
		}

		public float DistanceTo(CoordinateType other)
		{
			return Vector2.Distance(coordinate, other.coordinate);
		}

		public CoordinateType Add(CoordinateType other)
		{
			CoordinateType result;
			result.coordinate = coordinate + other.coordinate;
			return result;
		}

		public CoordinateType Subtract(CoordinateType other)
		{
			CoordinateType result;
			result.coordinate = coordinate - other.coordinate;
			return result;
		}

		public CoordinateType Multiply(float value)
		{
			CoordinateType result;
			result.coordinate = coordinate * value;
			return result;
		}

		public CoordinateType Normalize()
		{
			float length = coordinate.Length();

			if (length <= 0.0001f)
			{
				CoordinateType result = default;
				result.Set(1f, 0f);
				return result;
			}

			CoordinateType normalized = default;
			normalized.coordinate = coordinate / length;
			return normalized;
		}

		public bool Equals(CoordinateType other)
		{
			float epsilon = 0.0001f;

			return Math.Abs(coordinate.X - other.coordinate.X) < epsilon &&
			       Math.Abs(coordinate.Y - other.coordinate.Y) < epsilon;
		}

		public override bool Equals(object obj)
		{
			if (obj is CoordinateType other)
			{
				return Equals(other);
			}

			return false;
		}

		public override int GetHashCode()
		{
			float precision = 0.0001f;

			int x = (int)(coordinate.X / precision);
			int y = (int)(coordinate.Y / precision);

			return HashCode.Combine(x, y);
		}
	}
}