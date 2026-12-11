using Xunit;
using System;

namespace Game.Tests;

public class VectorTest
{
    [Fact]
    public void Add_Vectors_CorrectSum()
    {
        Vector v1 = new Vector(new int[] { 1, -1, 2 });
        Vector v2 = new Vector(new int[] { -1, 1, -2 });
        Vector expected = new Vector(new int[] { 0, 0, 0 });

        Vector result = v1 + v2;

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Add_Vectors_DifferentLength_ThrowsArgumentException()
    {
        Vector v1 = new Vector(new int[] { 1, 2, 3 });
        Vector v2 = new Vector(new int[] { 1, 2 });

        var exception = Assert.Throws<ArgumentException>(() => { Vector result = v1 + v2; });
        Assert.Equal("Vectors must be of the same length.", exception.Message);
    }

    [Fact]
    public void Add_Vectors_DifferentLength_ThrowsArgumentException2()
    {
        Vector v1 = new Vector(new int[] { 1, 2 });
        Vector v2 = new Vector(new int[] { 1, 2, 3 });

        var exception = Assert.Throws<ArgumentException>(() => { Vector result = v1 + v2; });
        Assert.Equal("Vectors must be of the same length.", exception.Message);
    }

    [Fact]
    public void Equals_SameCoordinates_DifferentObjects_ReturnsTrue()
    {
        Vector v1 = new Vector(new int[] { 1, 2 });
        Vector v2 = new Vector(new int[] { 1, 2 });

        Assert.True(v1.Equals(v2));
    }

    [Fact]
    public void EqualsOperator_SameCoordinates_DifferentObjects_ReturnsTrue()
    {
        Vector v1 = new Vector(new int[] { 1, 2 });
        Vector v2 = new Vector(new int[] { 1, 2 });

        Assert.True(v1 == v2);
    }

    [Fact]
    public void Equals_SameLengthDifferentCoordinates_ReturnsFalse()
    {
        Vector v1 = new Vector(new int[] { 1, 2 });
        Vector v2 = new Vector(new int[] { 2, 3 });

        Assert.False(v1.Equals(v2));
    }

    [Fact]
    public void NotEqualsOperator_DifferentCoordinates_ReturnsTrue()
    {
        Vector v1 = new Vector(new int[] { 1, 2 });
        Vector v2 = new Vector(new int[] { 2, 3 });

        Assert.True(v1 != v2);
    }

    [Fact]
    public void GetHashCode_ReturnsUniqueHashCode()
    {
        Vector v1 = new Vector(new int[] { 1, 2 });
        int hashCode = v1.GetHashCode();
        Assert.NotEqual(0, hashCode);
    }

    [Fact]
    public void Equals_Null_ReturnsFalse()
    {
        Vector v1 = new Vector(new int[] { 1, 2 });

        Assert.False(v1.Equals(null));
    }

    [Fact]
    public void Equals_DifferentType_ReturnsFalse()
    {
        Vector v1 = new Vector(new int[] { 1, 2 });

        Assert.False(v1.Equals("not a vector"));
    }

    [Fact]
    public void EqualityOperators_HandleNullsCorrectly()
    {
        Vector? v1 = new Vector(new int[] { 1, 2 });
        Vector? vSame = v1;
        Vector? vNull1 = null;
        Vector? vNull2 = null;

        Assert.True(v1 == vSame);
        Assert.True(vNull1 == vNull2);
        Assert.False(v1 == vNull1);
        Assert.False(vNull1 == v1);
        Assert.True(v1 != vNull1);
        Assert.False(vNull1 != vNull2);
    }

    [Fact]
    public void AdditionOperator_NullOperand_ThrowsArgumentNullException()
    {
        var v = new Vector(new int[] { 1, 2 });

        Assert.Throws<ArgumentNullException>(() => null! + v);
        Assert.Throws<ArgumentNullException>(() => v + null!);
    }

    [Fact]
    public void Constructor_CopiesArrayAndThrowsOnNull()
    {
        Assert.Throws<ArgumentNullException>(() => new Vector(null!));

        var raw = new int[] { 1, 2 };
        var vector = new Vector(raw);
        raw[0] = 99;

        Assert.Equal(new Vector(new int[] { 1, 2 }), vector);
    }

    [Fact]
    public void IndexerAndLength_ReturnExpectedValues()
    {
        var v = new Vector(new int[] { 10, 20, 30 });

        Assert.Equal(3, v.Length);
        Assert.Equal(10, v[0]);
        Assert.Equal(20, v[1]);
        Assert.Equal(30, v[2]);
    }

    [Fact]
    public void Subtract_Vectors_ReturnsDifferenceAndValidatesLength()
    {
        var v1 = new Vector(new int[] { 5, 3 });
        var v2 = new Vector(new int[] { 2, -1 });

        Assert.Equal(new Vector(new int[] { 3, 4 }), v1 - v2);
        Assert.Throws<ArgumentException>(() => v1 - new Vector(new int[] { 1 }));
    }

    [Fact]
    public void Multiply_ScalarAndVector_ReturnsScaledVector()
    {
        var v = new Vector(new int[] { 2, -3 });

        Assert.Equal(new Vector(new int[] { 6, -9 }), 3 * v);
        Assert.Equal(new Vector(new int[] { 6, -9 }), v * 3);
        Assert.Throws<ArgumentNullException>(() => 3 * (Vector)null!);
        Assert.Throws<ArgumentNullException>(() => (Vector)null! * 3);
    }
}
