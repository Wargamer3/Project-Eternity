using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The blows a body chains with a weapon in an action fight, in order, after the hands that hold it. Hands without a chain have the one of the others.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class TechniqueChain
    {
        // What the hands do: both are free, one holds the weapon or is the only one free, or both hold it.
        public enum Grips { FreeHands, OneHand, BothHands }

        private BlowChain _FreeHandsChain;
        private BlowChain _OneHandChain;
        private BlowChain _BothHandsChain;
        private BlowChain _PiercingOneHandChain;
        private BlowChain _PiercingBothHandsChain;
        private bool _KeepsFistsRaised;
        private bool _IsHeavy;

        public TechniqueChain()
        {
            _FreeHandsChain = new BlowChain();
            _OneHandChain = new BlowChain();
            _BothHandsChain = new BlowChain();
            _PiercingOneHandChain = new BlowChain();
            _PiercingBothHandsChain = new BlowChain();
        }

        public TechniqueChain(BinaryReader BR)
        {
            _FreeHandsChain = new BlowChain(BR);
            _OneHandChain = new BlowChain(BR);
            _BothHandsChain = new BlowChain(BR);
            _PiercingOneHandChain = new BlowChain(BR);
            _PiercingBothHandsChain = new BlowChain(BR);
            _KeepsFistsRaised = BR.ReadBoolean();
            _IsHeavy = BR.ReadBoolean();
        }

        public void Write(BinaryWriter BW)
        {
            _FreeHandsChain.Write(BW);
            _OneHandChain.Write(BW);
            _BothHandsChain.Write(BW);
            _PiercingOneHandChain.Write(BW);
            _PiercingBothHandsChain.Write(BW);
            BW.Write(_KeepsFistsRaised);
            BW.Write(_IsHeavy);
        }

        // Empty for a technique without any chain.
        public BlowChain GetBlows(Grips Grip, string DamageType)
        {
            if (DamageType == "Piercing" && Grip == Grips.BothHands && _PiercingBothHandsChain.Count > 0)
            {
                return _PiercingBothHandsChain;
            }

            if (DamageType == "Piercing" && Grip == Grips.OneHand && _PiercingOneHandChain.Count > 0)
            {
                return _PiercingOneHandChain;
            }

            if (Grip == Grips.BothHands && _BothHandsChain.Count > 0)
            {
                return _BothHandsChain;
            }

            if (Grip == Grips.FreeHands && _FreeHandsChain.Count > 0)
            {
                return _FreeHandsChain;
            }

            if (_OneHandChain.Count > 0)
            {
                return _OneHandChain;
            }

            if (_FreeHandsChain.Count > 0)
            {
                return _FreeHandsChain;
            }

            return _BothHandsChain;
        }

        public override string ToString()
        {
            return string.Empty;
        }

        #region Properties

        [Category("Chain"),
        DisplayName("Free hands"),
        Description("The blows of a body that holds nothing.")]
        public BlowChain FreeHandsChain
        {
            get
            {
                return _FreeHandsChain;
            }
            set
            {
                _FreeHandsChain = value;
            }
        }

        [Category("Chain"),
        DisplayName("One hand"),
        Description("The blows with a weapon held in one hand. For the bare hands: when one of them carries a shield, or wears what it strikes with.")]
        public BlowChain OneHandChain
        {
            get
            {
                return _OneHandChain;
            }
            set
            {
                _OneHandChain = value;
            }
        }

        [Category("Chain"),
        DisplayName("Both hands"),
        Description("The blows with a weapon held in both hands.")]
        public BlowChain BothHandsChain
        {
            get
            {
                return _BothHandsChain;
            }
            set
            {
                _BothHandsChain = value;
            }
        }

        [Category("Chain"),
        DisplayName("One hand, piercing"),
        Description("The same for a weapon that deals piercing damage. Leave it empty for the blows of the others.")]
        public BlowChain PiercingOneHandChain
        {
            get
            {
                return _PiercingOneHandChain;
            }
            set
            {
                _PiercingOneHandChain = value;
            }
        }

        [Category("Chain"),
        DisplayName("Both hands, piercing"),
        Description("The same for a weapon that deals piercing damage. Leave it empty for the blows of the others.")]
        public BlowChain PiercingBothHandsChain
        {
            get
            {
                return _PiercingBothHandsChain;
            }
            set
            {
                _PiercingBothHandsChain = value;
            }
        }

        [Category("Chain"),
        DisplayName("Fists stay raised"),
        Description("The body keeps its fists up for a moment after its last blow."),
        DefaultValue(false)]
        public bool KeepsFistsRaised
        {
            get
            {
                return _KeepsFistsRaised;
            }
            set
            {
                _KeepsFistsRaised = value;
            }
        }

        [Category("Chain"),
        DisplayName("Heavy"),
        Description("A creature shows its blow longer before it strikes, for its foe to dodge it. It always does with a weapon held in both hands."),
        DefaultValue(false)]
        public bool IsHeavy
        {
            get
            {
                return _IsHeavy;
            }
            set
            {
                _IsHeavy = value;
            }
        }

        #endregion
    }
}
