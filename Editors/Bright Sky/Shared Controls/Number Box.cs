using System;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A number field that shows a number with just the decimals it has, and steps by the last of them.
    /// </summary>
    public class NumberBox : NumericUpDown
    {
        private const decimal LargestFraction = 1000000000000m;
        private const int ScaleShift = 16;
        private const int ScaleMask = 0xFF;

        private readonly Type NumberType;

        public NumberBox(Type NumberType)
        {
            this.NumberType = NumberType;
            if (NumberType == typeof(int))
            {
                Minimum = int.MinValue;
                Maximum = int.MaxValue;
            }
            else
            {
                Minimum = -LargestFraction;
                Maximum = LargestFraction;
            }
        }

        public object GetNumber()
        {
            if (NumberType == typeof(int))
            {
                return (int)Value;
            }

            return (float)Value;
        }

        public void ShowNumber(object ShownNumber)
        {
            Value = Convert.ToDecimal(ShownNumber);
        }

        /// <summary>
        /// Takes the text still being typed, which the box otherwise only reads when the user leaves it.
        /// </summary>
        public void ReadText()
        {
            if (UserEdit)
            {
                ValidateEditText();
            }
        }

        protected override void OnValueChanged(EventArgs e)
        {
            if (NumberType == typeof(int))
            {
                // The value set here is the one the user reads: a whole number has no decimals.
                if (Value != decimal.Truncate(Value))
                {
                    Value = decimal.Truncate(Value);
                    return;
                }
            }
            else
            {
                int DecimalCount = (decimal.GetBits(Value)[3] >> ScaleShift) & ScaleMask;
                DecimalPlaces = DecimalCount;
                Increment = new decimal(1, 0, 0, false, (byte)DecimalCount);
            }

            base.OnValueChanged(e);
        }

        protected override void OnValidating(System.ComponentModel.CancelEventArgs e)
        {
            ReadText();
            base.OnValidating(e);
        }
    }
}
