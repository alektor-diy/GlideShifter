using GlideShifter.Services;
using GlideShifter.Models;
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
    public void ConvertsHorizontalMovement()
    {
        var converter = new ScrollConverter();
        var sent = new List<int>();

        var result = converter.ProcessHorizontalMovement(8, 1.0, 8.0, false, value => Add(sent, value));

        Assert.Equal(1, result);
        Assert.Equal(new[] { 120 }, sent);
    }

    [Fact]
    public void ReversesHorizontalDirection()
    {
        var converter = new ScrollConverter();
        var sent = new List<int>();

        var result = converter.ProcessHorizontalMovement(8, 1.0, 8.0, true, value => Add(sent, value));

        Assert.Equal(-1, result);
        Assert.Equal(new[] { -120 }, sent);
    }

    [Fact]
    public void HorizontalAndVerticalConvertersKeepSeparateAccumulators()
    {
        var vertical = new ScrollConverter();
        var horizontal = new ScrollConverter();

        vertical.ProcessVerticalMovement(4, 1.0, 8.0, false, _ => true);
        horizontal.ProcessHorizontalMovement(3, 1.0, 8.0, false, _ => true);

        Assert.Equal(4, vertical.Accumulator);
        Assert.Equal(3, horizontal.Accumulator);
    }

    [Fact]
    public void ResetClearsAccumulator()
    {
        var converter = new ScrollConverter();
        converter.ProcessVerticalMovement(4, 1.0, 8.0, false, _ => true);

        converter.Reset();

        Assert.Equal(0, converter.Accumulator);
    }

    [Theory]
    [InlineData(0x10)]
    [InlineData(0x11)]
    [InlineData(0x12)]
    [InlineData(0x1B)]
    [InlineData(0x5B)]
    [InlineData(0x5C)]
    [InlineData(0xA0)]
    [InlineData(0xA1)]
    [InlineData(0xA2)]
    [InlineData(0xA3)]
    [InlineData(0xA4)]
    [InlineData(0xA5)]
    public void RejectsReservedScrollKeys(int virtualKeyCode)
    {
        Assert.True(ScrollKeyPolicy.IsProhibited(virtualKeyCode));
    }

    [Theory]
    [InlineData(0x08)]
    [InlineData(0x09)]
    [InlineData(0x0D)]
    [InlineData(0x13)]
    [InlineData(0x14)]
    [InlineData(0x20)]
    [InlineData(0x25)]
    [InlineData(0x26)]
    [InlineData(0x27)]
    [InlineData(0x28)]
    [InlineData(0x2C)]
    [InlineData(0x2E)]
    [InlineData(0x90)]
    [InlineData(0x91)]
    public void WarnsForCautionScrollKeys(int virtualKeyCode)
    {
        Assert.True(ScrollKeyPolicy.NeedsCaution(virtualKeyCode));
        Assert.False(ScrollKeyPolicy.IsProhibited(virtualKeyCode));
    }

    [Theory]
    [InlineData(0x30)]
    [InlineData(0x39)]
    [InlineData(0x41)]
    [InlineData(0x5A)]
    [InlineData(0xBA)]
    [InlineData(0xDE)]
    public void WarnsForTypingScrollKeys(int virtualKeyCode)
    {
        Assert.True(ScrollKeyPolicy.NeedsCaution(virtualKeyCode));
        Assert.False(ScrollKeyPolicy.IsProhibited(virtualKeyCode));
    }

    [Theory]
    [InlineData(0x7C)]
    [InlineData(0x87)]
    public void DoesNotWarnForRecommendedFunctionKeys(int virtualKeyCode)
    {
        Assert.False(ScrollKeyPolicy.NeedsCaution(virtualKeyCode));
        Assert.False(ScrollKeyPolicy.IsProhibited(virtualKeyCode));
    }

    private static bool Add(List<int> values, int value)
    {
        values.Add(value);
        return true;
    }
}
