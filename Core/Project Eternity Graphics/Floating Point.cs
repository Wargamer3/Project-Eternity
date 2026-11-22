namespace ProjectEternity.Core.Graphics
{
    public static class FloatingPoint
    {
        public static bool IsFinite(float Value)
        {
            return !float.IsNaN(Value) && !float.IsInfinity(Value);
        }

        public static bool IsFinite(double Value)
        {
            return !double.IsNaN(Value) && !double.IsInfinity(Value);
        }
    }
}
