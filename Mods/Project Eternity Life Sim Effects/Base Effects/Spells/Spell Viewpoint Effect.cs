using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell sees or hears from somewhere else: from the creature the spell is cast at, from the middle of its area, or from the image it makes. Its player
    // looks from there (Spell Switches Viewpoint).
    public sealed class SpellViewpointEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Viewpoint";

        private SpellViewpoint.Places _Place = SpellViewpoint.Places.Target;
        private bool _GivesSight = true;
        private int _HearingFeet = 0;
        private bool _ReplacesOwnSenses = true;

        public SpellViewpointEffect()
            : base(Name, false)
        {
        }

        public SpellViewpointEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Place = (SpellViewpoint.Places)BR.ReadByte();
            _GivesSight = BR.ReadBoolean();
            _HearingFeet = BR.ReadInt32();
            _ReplacesOwnSenses = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Place);
            BW.Write(_GivesSight);
            BW.Write(_HearingFeet);
            BW.Write(_ReplacesOwnSenses);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.Viewpoint = new SpellViewpoint(LastingSpell, _Place, _GivesSight, _HearingFeet, _ReplacesOwnSenses);
            return "Sees from afar";
        }

        protected override BaseEffect DoCopy()
        {
            SpellViewpointEffect NewEffect = new SpellViewpointEffect(Params);
            NewEffect._Place = _Place;
            NewEffect._GivesSight = _GivesSight;
            NewEffect._HearingFeet = _HearingFeet;
            NewEffect._ReplacesOwnSenses = _ReplacesOwnSenses;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellViewpointEffect CopyEffect = (SpellViewpointEffect)Copy;
            _Place = CopyEffect._Place;
            _GivesSight = CopyEffect._GivesSight;
            _HearingFeet = CopyEffect._HearingFeet;
            _ReplacesOwnSenses = CopyEffect._ReplacesOwnSenses;
        }

        #region Properties

        [Category("Senses")]
        [Description("Where it sees and hears from: Target, AreaCenter or Image.")]
        [DefaultValue(SpellViewpoint.Places.Target)]
        public SpellViewpoint.Places Place
        {
            get
            {
                return _Place;
            }

            set
            {
                _Place = value;
            }
        }

        [Category("Senses")]
        [Description("True when it sees from there.")]
        [DefaultValue(true)]
        public bool GivesSight
        {
            get
            {
                return _GivesSight;
            }

            set
            {
                _GivesSight = value;
            }
        }

        [Category("Senses")]
        [Description("How far it hears from there, in feet. 0 for no hearing.")]
        [DefaultValue(0)]
        public int HearingFeet
        {
            get
            {
                return _HearingFeet;
            }

            set
            {
                _HearingFeet = value;
            }
        }

        [Category("Senses")]
        [Description("True when it senses nothing around its own body while it looks from there.")]
        [DefaultValue(true)]
        public bool ReplacesOwnSenses
        {
            get
            {
                return _ReplacesOwnSenses;
            }

            set
            {
                _ReplacesOwnSenses = value;
            }
        }

        #endregion
    }
}
