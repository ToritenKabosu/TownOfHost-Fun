using System;

namespace TownOfHost
{
    public abstract class ValueRule<T>
    {
        public T MinValue { get; protected set; }
        public T MaxValue { get; protected set; }
        public T Step { get; protected set; }

        public ValueRule(T minValue, T maxValue, T step)
        {
            MinValue = minValue;
            MaxValue = maxValue;
            Step = step;
        }
        public ValueRule((T, T, T) tuple)
        : this(tuple.Item1, tuple.Item2, tuple.Item3)
        { }

        public abstract int RepeatIndex(int value);
        public abstract T GetValueByIndex(int index);
        public abstract int GetNearestIndex(T num);
    }

    public class IntegerValueRule : ValueRule<int>
    {
        public IntegerValueRule(int minValue, int maxValue, int step)
        : base(minValue, maxValue, step) { }
        public IntegerValueRule((int, int, int) tuple)
        : base(tuple) { }

        public static implicit operator IntegerValueRule((int, int, int) tuple)
            => new(tuple);

        public override int RepeatIndex(int value)
        {
            int step = Step == 0 ? 1 : (Step < 0 ? -Step : Step);
            int min = Math.Min(MinValue, MaxValue);
            int max = Math.Max(MinValue, MaxValue);
            int maxIndex = (max - min) / step;
            if (maxIndex < 0) maxIndex = 0;
            value = value % (maxIndex + 1);
            if (value < 0) value = maxIndex;
            return value;
        }

        public override int GetValueByIndex(int index)
        {
            int step = Step == 0 ? 1 : (Step < 0 ? -Step : Step);
            int min = Math.Min(MinValue, MaxValue);
            return RepeatIndex(index) * step + min;
        }

        public override int GetNearestIndex(int num)
        {
            int step = Step == 0 ? 1 : (Step < 0 ? -Step : Step);
            int min = Math.Min(MinValue, MaxValue);
            int max = Math.Max(MinValue, MaxValue);
            int maxIndex = (max - min) / step;
            if (maxIndex < 0) maxIndex = 0;
            return Math.Clamp((int)Math.Round((num - min) / (float)step), 0, maxIndex);
        }
    }

    public class FloatValueRule : ValueRule<float>
    {
        public FloatValueRule(float minValue, float maxValue, float step)
        : base(minValue, maxValue, step) { }
        public FloatValueRule((float, float, float) tuple)
        : base(tuple) { }

        public static implicit operator FloatValueRule((float, float, float) tuple)
            => new(tuple);

        public override int RepeatIndex(int value)
        {
            float step = Step == 0f ? 1f : (Step < 0f ? -Step : Step);
            float min = Math.Min(MinValue, MaxValue);
            float max = Math.Max(MinValue, MaxValue);
            int maxIndex = (int)((max - min) / step);
            if (maxIndex < 0) maxIndex = 0;
            value = value % (maxIndex + 1);
            if (value < 0) value = maxIndex;
            return value;
        }

        public override float GetValueByIndex(int index)
        {
            float step = Step == 0f ? 1f : (Step < 0f ? -Step : Step);
            float min = Math.Min(MinValue, MaxValue);
            //丸め誤差対策でdecimal型にして計算し、float型にして返す
            decimal ss = RepeatIndex(index) * (decimal)step + (decimal)min;
            return (float)ss;
        }

        public override int GetNearestIndex(float num)
        {
            float step = Step == 0f ? 1f : (Step < 0f ? -Step : Step);
            float min = Math.Min(MinValue, MaxValue);
            float max = Math.Max(MinValue, MaxValue);
            int maxIndex = (int)((max - min) / step);
            if (maxIndex < 0) maxIndex = 0;
            return Math.Clamp((int)Math.Round((num - min) / step), 0, maxIndex);
        }
    }
}