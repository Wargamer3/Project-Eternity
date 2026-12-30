using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the spell does for the breath of the creatures it affects, in water or where there is no air.
    public sealed class SpellHelpsBreathingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Helps Breathing";

        private bool _GivesAir = false;
        private bool _GivesWaterBreath = false;
        private bool _KeepsAfloat = false;
        private int _AddedRounds = 0;
        private bool _KeepsBreathWhenHit = false;
        private int _SpokenRounds = 0;

        public SpellHelpsBreathingEffect()
            : base(Name, false)
        {
        }

        public SpellHelpsBreathingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GivesAir = BR.ReadBoolean();
            _GivesWaterBreath = BR.ReadBoolean();
            _KeepsAfloat = BR.ReadBoolean();
            _AddedRounds = BR.ReadInt32();
            _KeepsBreathWhenHit = BR.ReadBoolean();
            _SpokenRounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GivesAir);
            BW.Write(_GivesWaterBreath);
            BW.Write(_KeepsAfloat);
            BW.Write(_AddedRounds);
            BW.Write(_KeepsBreathWhenHit);
            BW.Write(_SpokenRounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            SpellBreathGift Gift = new SpellBreathGift();
            Gift.GivesAir = _GivesAir;
            Gift.GivesWaterBreath = _GivesWaterBreath;
            Gift.KeepsAfloat = _KeepsAfloat;
            Gift.AddedRounds = _AddedRounds;
            Gift.KeepsBreathWhenHit = _KeepsBreathWhenHit;
            Gift.SpokenRounds = _SpokenRounds;
            LastingSpell.BreathGift = Gift;
            return "Helps breathing";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHelpsBreathingEffect NewEffect = new SpellHelpsBreathingEffect(Params);
            NewEffect._GivesAir = _GivesAir;
            NewEffect._GivesWaterBreath = _GivesWaterBreath;
            NewEffect._KeepsAfloat = _KeepsAfloat;
            NewEffect._AddedRounds = _AddedRounds;
            NewEffect._KeepsBreathWhenHit = _KeepsBreathWhenHit;
            NewEffect._SpokenRounds = _SpokenRounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHelpsBreathingEffect CopyEffect = (SpellHelpsBreathingEffect)Copy;
            _GivesAir = CopyEffect._GivesAir;
            _GivesWaterBreath = CopyEffect._GivesWaterBreath;
            _KeepsAfloat = CopyEffect._KeepsAfloat;
            _AddedRounds = CopyEffect._AddedRounds;
            _KeepsBreathWhenHit = CopyEffect._KeepsBreathWhenHit;
            _SpokenRounds = CopyEffect._SpokenRounds;
        }

        #region Properties

        [Category("Breath")]
        [Description("True when they need no air, as in a bubble of it.")]
        [DefaultValue(false)]
        public bool GivesAir
        {
            get
            {
                return _GivesAir;
            }

            set
            {
                _GivesAir = value;
            }
        }

        [Category("Breath")]
        [Description("True when they breathe water.")]
        [DefaultValue(false)]
        public bool GivesWaterBreath
        {
            get
            {
                return _GivesWaterBreath;
            }

            set
            {
                _GivesWaterBreath = value;
            }
        }

        [Category("Breath")]
        [Description("True when they float: water never goes over their head.")]
        [DefaultValue(false)]
        public bool KeepsAfloat
        {
            get
            {
                return _KeepsAfloat;
            }

            set
            {
                _KeepsAfloat = value;
            }
        }

        [Category("Breath")]
        [Description("How many more rounds they can hold their breath.")]
        [DefaultValue(0)]
        public int AddedRounds
        {
            get
            {
                return _AddedRounds;
            }

            set
            {
                _AddedRounds = value;
            }
        }

        [Category("Breath")]
        [Description("True when a critical hit doesn't take their breath away.")]
        [DefaultValue(false)]
        public bool KeepsBreathWhenHit
        {
            get
            {
                return _KeepsBreathWhenHit;
            }

            set
            {
                _KeepsBreathWhenHit = value;
            }
        }

        [Category("Breath")]
        [Description("The rounds of air they lose when they cast a spell with words. 0 for all of them.")]
        [DefaultValue(0)]
        public int SpokenRounds
        {
            get
            {
                return _SpokenRounds;
            }

            set
            {
                _SpokenRounds = value;
            }
        }

        #endregion
    }
}
