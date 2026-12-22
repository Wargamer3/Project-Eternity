using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// A vector of a shader, sent only when it changes, as ShaderNumber does.
    /// </summary>
    internal sealed class ShaderVector
    {
        private readonly EffectParameter Parameter;
        // Different from everything, so the first value is always sent.
        private Vector4 LastValue;

        public ShaderVector(EffectParameter Parameter)
        {
            this.Parameter = Parameter;
            LastValue = new Vector4(float.NaN);
        }

        public void SetValue(Vector2 Value)
        {
            if (Value.X != LastValue.X || Value.Y != LastValue.Y)
            {
                LastValue = new Vector4(Value, 0, 0);
                Parameter.SetValue(Value);
            }
        }

        public void SetValue(Vector3 Value)
        {
            if (Value.X != LastValue.X || Value.Y != LastValue.Y || Value.Z != LastValue.Z)
            {
                LastValue = new Vector4(Value, 0);
                Parameter.SetValue(Value);
            }
        }

        public void SetValue(Vector4 Value)
        {
            if (Value != LastValue)
            {
                LastValue = Value;
                Parameter.SetValue(Value);
            }
        }
    }
}
