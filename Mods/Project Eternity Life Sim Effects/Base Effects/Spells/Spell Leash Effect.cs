using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell holds the creature on a leash: it can't go farther than a length from the user of the spell, or from the place where the spell caught it. A leash can also
    // drag the creature behind what holds it, as something stuck to it.
    public sealed class SpellLeashEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Leash";

        private string _When = "Always";
        private SpellLeash.Anchors _Anchor = SpellLeash.Anchors.SpellUser;
        private SpellLeash.TiedCreatures _Tied = SpellLeash.TiedCreatures.Target;
        private int _LengthFeet = 0;
        private bool _DragsCreature = false;

        public SpellLeashEffect()
            : base(Name, false)
        {
        }

        public SpellLeashEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _Anchor = (SpellLeash.Anchors)BR.ReadByte();
            _Tied = (SpellLeash.TiedCreatures)BR.ReadByte();
            _LengthFeet = BR.ReadInt32();
            _DragsCreature = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write((byte)_Anchor);
            BW.Write((byte)_Tied);
            BW.Write(_LengthFeet);
            BW.Write(_DragsCreature);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.ListLeash.Add(new SpellLeash(_When, _Anchor, _Tied, _LengthFeet, _DragsCreature));
            return "Leash of " + _LengthFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLeashEffect NewEffect = new SpellLeashEffect(Params);
            NewEffect._When = _When;
            NewEffect._Anchor = _Anchor;
            NewEffect._Tied = _Tied;
            NewEffect._LengthFeet = _LengthFeet;
            NewEffect._DragsCreature = _DragsCreature;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLeashEffect CopyEffect = (SpellLeashEffect)Copy;
            _When = CopyEffect._When;
            _Anchor = CopyEffect._Anchor;
            _Tied = CopyEffect._Tied;
            _LengthFeet = CopyEffect._LengthFeet;
            _DragsCreature = CopyEffect._DragsCreature;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees of the result it is for, separated by |, as Failure for a failure or worse, FailureOnly, Success, Hit or Always.")]
        [DefaultValue("Always")]
        public string When
        {
            get
            {
                return _When;
            }

            set
            {
                _When = value;
            }
        }

        [Category("Leash")]
        [Description("What the creature is tied to: the user of the spell, or the place where the spell caught it.")]
        [DefaultValue(SpellLeash.Anchors.SpellUser)]
        public SpellLeash.Anchors Anchor
        {
            get
            {
                return _Anchor;
            }

            set
            {
                _Anchor = value;
            }
        }

        [Category("Leash")]
        [Description("Who is on the leash: the target, the user of the spell, tied to the target, or both to each other.")]
        [DefaultValue(SpellLeash.TiedCreatures.Target)]
        public SpellLeash.TiedCreatures Tied
        {
            get
            {
                return _Tied;
            }

            set
            {
                _Tied = value;
            }
        }

        [Category("Leash")]
        [Description("How far the creature can go, in feet. 0 for the distance between the two as the spell takes hold.")]
        [DefaultValue(0)]
        public int LengthFeet
        {
            get
            {
                return _LengthFeet;
            }

            set
            {
                _LengthFeet = value;
            }
        }

        [Category("Leash")]
        [Description("True when what holds the creature drags it along instead of breaking the leash.")]
        [DefaultValue(false)]
        public bool DragsCreature
        {
            get
            {
                return _DragsCreature;
            }

            set
            {
                _DragsCreature = value;
            }
        }

        #endregion
    }
}
