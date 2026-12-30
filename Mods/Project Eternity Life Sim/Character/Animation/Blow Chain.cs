using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Blows that follow each other in an action fight. An editor shows their gestures in order.
    [TypeConverter(typeof(TextConverter))]
    public sealed class BlowChain : List<ChainedBlow>
    {
        public sealed class TextConverter : CollectionConverter
        {
            public override object ConvertTo(ITypeDescriptorContext Context, CultureInfo Culture, object Value, Type DestinationType)
            {
                if (DestinationType == typeof(string) && Value != null)
                {
                    return Value.ToString();
                }

                return base.ConvertTo(Context, Culture, Value, DestinationType);
            }
        }

        public BlowChain()
        {
        }

        public BlowChain(BinaryReader BR)
        {
            byte BlowCount = BR.ReadByte();
            for (int B = 0; B < BlowCount; B++)
            {
                Add(new ChainedBlow(BR));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write((byte)Count);
            foreach (ChainedBlow WrittenBlow in this)
            {
                WrittenBlow.Write(BW);
            }
        }

        public override string ToString()
        {
            return string.Join(", ", this);
        }
    }
}
