using System;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// A number of a shader, sent only when it changes: MonoGame uploads all the values of a shader again as soon as one is set, even to what it was.
    /// </summary>
    internal sealed class ShaderNumber
    {
        private readonly EffectParameter Parameter;
        // Different from everything, so the first value is always sent.
        private float LastValue;

        public ShaderNumber(EffectParameter Parameter)
        {
            this.Parameter = Parameter;
            LastValue = float.NaN;
        }

        public void SetValue(float Value)
        {
            if (Value != LastValue)
            {
                LastValue = Value;
                Parameter.SetValue(Value);
            }
        }

        public void SetValue(int Value)
        {
            if (Value != LastValue)
            {
                LastValue = Value;
                Parameter.SetValue(Value);
            }
        }

        public void SetValue(bool Value)
        {
            float Number = Convert.ToSingle(Value);
            if (Number != LastValue)
            {
                LastValue = Number;
                Parameter.SetValue(Value);
            }
        }
    }
}
