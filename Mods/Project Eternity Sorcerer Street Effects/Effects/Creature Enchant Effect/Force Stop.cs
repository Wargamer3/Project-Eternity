using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ForceStopEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Force Stop";

        private bool _EndsWhenTriggered = false;

        public ForceStopEffect()
            : base(Name, false)
        {
        }

        public ForceStopEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _EndsWhenTriggered = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_EndsWhenTriggered);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CardAbilities Abilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.ForceStop = true;
            Abilities.ForceStopOnce = _EndsWhenTriggered;
            return "Force Stop";
        }

        protected override BaseEffect DoCopy()
        {
            ForceStopEffect NewEffect = new ForceStopEffect(Params);
            NewEffect._EndsWhenTriggered = _EndsWhenTriggered;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ForceStopEffect NewEffect = (ForceStopEffect)Copy;
            _EndsWhenTriggered = NewEffect._EndsWhenTriggered;
        }

        #region Properties

        [Category("Effects")]
        [Description("Removes the creature's enchantment after it stops a player.")]
        [DefaultValue(false)]
        public bool EndsWhenTriggered
        {
            get
            {
                return _EndsWhenTriggered;
            }
            set
            {
                _EndsWhenTriggered = value;
            }
        }

        #endregion
    }
}
