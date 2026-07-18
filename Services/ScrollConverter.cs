using GlideShifter.Hooks;

namespace GlideShifter.Services;

internal sealed class ScrollConverter
{
    private double _accumulator;

    public double Accumulator => _accumulator;

    public void Reset()
    {
        _accumulator = 0;
    }

    public int ProcessVerticalMovement(
        int deltaY,
        double sensitivity,
        double threshold,
        bool reverseVertical,
        Func<int, bool> sendWheel,
        int maxSteps = 6)
    {
        return ProcessMovement(deltaY, sensitivity, threshold, reverseVertical, sendWheel, -1, maxSteps);
    }

    public int ProcessHorizontalMovement(
        int deltaX,
        double sensitivity,
        double threshold,
        bool reverseHorizontal,
        Func<int, bool> sendWheel,
        int maxSteps = 6)
    {
        return ProcessMovement(deltaX, sensitivity, threshold, reverseHorizontal, sendWheel, 1, maxSteps);
    }

    private int ProcessMovement(
        int delta,
        double sensitivity,
        double threshold,
        bool reverse,
        Func<int, bool> sendWheel,
        int wheelSign,
        int maxSteps)
    {
        if (delta == 0 || sensitivity <= 0 || threshold <= 0)
        {
            return 0;
        }

        _accumulator += delta * sensitivity;
        var steps = (int)(Math.Abs(_accumulator) / threshold);
        steps = Math.Min(steps, Math.Max(1, maxSteps));
        if (steps == 0)
        {
            return 0;
        }

        var direction = Math.Sign(_accumulator);
        _accumulator -= direction * steps * threshold;

        var wheelDirection = direction * wheelSign;
        if (reverse)
        {
            wheelDirection *= -1;
        }

        for (var i = 0; i < steps; i++)
        {
            if (!sendWheel(wheelDirection * NativeMethods.WHEEL_DELTA))
            {
                return 0;
            }
        }

        return steps * wheelDirection;
    }
}
