using System;
using System.Numerics;

namespace CitosIALib.Map
{
	public class CoordinateType : ICoordType<float, CoordinateType>, IEquatable<CoordinateType>
	{
		private Vector2 coordinate;

		public void Init(params float[] parameter)
		{
			if (parameter == null || parameter.Length < 2)
			{
				throw new ArgumentException("Invalid parameters");
			}

			coordinate = new Vector2(parameter[0], parameter[1]);
		}

		public float[] GetXY()
		{
			float[] result = new float[2];
			result[0] = coordinate.X;
			result[1] = coordinate.Y;
			return result;
		}

		public float DistanceTo(CoordinateType other)
		{
			return Vector2.Distance(coordinate, other.coordinate);
		}

		public CoordinateType Add(CoordinateType other)
		{
			CoordinateType result = new CoordinateType();
			result.coordinate = this.coordinate + other.coordinate;
			return result;
		}

		public CoordinateType Subtract(CoordinateType other)
		{
			CoordinateType result = new CoordinateType();
			result.coordinate = this.coordinate - other.coordinate;
			return result;
		}

		public CoordinateType Multiply(float value)
		{
			CoordinateType result = new CoordinateType();
			result.coordinate = this.coordinate * value;
			return result;
		}

		public CoordinateType Normalize()
		{
			if (coordinate.Length() <= 0.0001f)
				return this;

			CoordinateType result = new CoordinateType();
			result.coordinate = Vector2.Normalize(coordinate);
			return result;
		}

		public bool Equals(CoordinateType other)
		{
			if (other == null)
				return false;

			float epsilon = 0.0001f;

			return Math.Abs(coordinate.X - other.coordinate.X) < epsilon &&
			       Math.Abs(coordinate.Y - other.coordinate.Y) < epsilon;
		}

		public override bool Equals(object obj)
		{
			CoordinateType other = obj as CoordinateType;
			if (other == null)
				return false;

			return Equals(other);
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