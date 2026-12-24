using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature that lands takes the damage of a shorter fall, and can stay on its feet. Read at the Lands From A Fall moment.
    public sealed class ShortensFallEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Shortens Fall";

        private int _Feet = 10;
        private bool _LandsOnFeet = true;

        public ShortensFallEffect()
            : base(Name, false)
        {
        }

        public ShortensFallEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
            _LandsOnFeet = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
            BW.Write(_LandsOnFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            FallLanding TriggeringLanding = Params.SpellCastContext.Trigger.Landing;
            TriggeringLanding.IgnoredFeet += _Feet;
            TriggeringLanding.LandsOnFeet = TriggeringLanding.LandsOnFeet || _LandsOnFeet;
            return "Shorter fall";
        }

        // The AI only eases what happens to a creature that isn't its enemy.
        public override bool PreviewForAI()
        {
            return !Params.BattleContext.Fight.Relations.IsEnemy(Params.BattleContext.Self, Params.SpellCastContext.Trigger.TriggeringCreature);
        }

        protected override BaseEffect DoCopy()
        {
            ShortensFallEffect NewEffect = new ShortensFallEffect(Params);
            NewEffect._Feet = _Feet;
            NewEffect._LandsOnFeet = _LandsOnFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ShortensFallEffect CopyEffect = (ShortensFallEffect)Copy;
            _Feet = CopyEffect._Feet;
            _LandsOnFeet = CopyEffect._LandsOnFeet;
        }

        #region Properties

        [Category("Fall")]
        [Description("How many feet the fall counts for less.")]
        [DefaultValue(10)]
        public int Feet
        {
            get
            {
                return _Feet;
            }
            set
            {
                _Feet = value;
            }
        }

        [Category("Fall")]
        [Description("True when the creature lands on its feet even when the fall hurts it.")]
        [DefaultValue(true)]
        public bool LandsOnFeet
        {
            get
            {
                return _LandsOnFeet;
            }
            set
            {
                _LandsOnFeet = value;
            }
        }

        #endregion
    }
}
