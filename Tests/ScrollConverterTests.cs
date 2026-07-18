using GlideShifter.Services;
using Xunit;

namespace GlideShifter.Tests;

public sealed class ScrollConverterTests
{
    [Fact]
    public void AccumulatesMovementUntilThreshold()
    {
        var converter = new ScrollConverter();
        var sent = new List<int>();

        var first = converter.ProcessVerticalMovement(3, 1.0, 8.0, false, value => Add(sent, value));
        var second = converter.ProcessVerticalMovement(5, 1.0, 8.0, false, value => Add(sent, value));

        Assert.Equal(0, first);
        Assert.Equal(-1, second);
        Assert.Equal(new[] { -120 }, sent);
        Assert.Equal(0, converter.Accumulator);
    }

    [Fact]
    public void CarriesRemainderForward()
    {
        var converter = new ScrollConverter();
        var sent = new List<int>();

        var result = converter.ProcessVerticalMovement(10, 1.0, 8.0, false, value => Add(sent, value));

        Assert.Equal(-1, result);
        Assert.Equal(new[] { -120 }, sent);
        Assert.Equal(2, converter.Accumulator);
    }

    [Fact]
    public void AppliesSensitivityBeforeThreshold()
    {
        var converter = new ScrollConverter();
        var sent = new List<int>();

        var result = converter.ProcessVerticalMovement(4, 2.0, 8.0, false, value => Add(sent, value));

        Assert.Equal(-1, result);
        Assert.Equal(new[] { -120 }, sent);
    }

    [Fact]
    public void ReversesVerticalDirection()
    {
        var converter = new ScrollConverter();
        var sent = new List<int>();

        var result = converter.ProcessVerticalMovement(8, 1.0, 8.0, true, value => Add(sent, value));

        Assert.Equal(1, result);
        Assert.Equal(new[] { 120 }, sent);
    }

    [Fact]
    public void ResetClearsAccumulator()
    {
        var converter = new ScrollConverter();
        converter.ProcessVerticalMovement(4, 1.0, 8.0, false, _ => true);

        converter.Reset();

        Assert.Equal(0, converter.Accumulator);
    }

    private static bool Add(List<int> values, int value)
    {
        values.Add(value);
        return true;
    }
}
