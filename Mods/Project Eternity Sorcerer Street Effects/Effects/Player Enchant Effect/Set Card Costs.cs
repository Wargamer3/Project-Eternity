using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetCardCostsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Card Costs";

        private float _Multiplier = 1;

        public SetCardCostsEffect()
            : base(Name, false)
        {
        }

        public SetCardCostsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }


        protected override void Load(BinaryReader BR)
        {
            Multiplier = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(Multiplier);
        }

        public override bool CanActivate()
        {
            return ProjectEternity.Core.Graphics.FloatingPoint.IsFinite(Multiplier) && Multiplier >= 0;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player.PlayerAbilities Abilities = Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.CreatureCostMultiplier = Multiplier;
            Abilities.SpellCostMultiplier = Multiplier;
            Abilities.ItemCostMultiplier = Multiplier;
            return "Set card costs";
        }

        protected override BaseEffect DoCopy()
        {
            return new SetCardCostsEffect(Params) { Multiplier = Multiplier };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            Multiplier = ((SetCardCostsEffect)Copy).Multiplier;
        }

        #region Properties

        [Category("Effects")]
        [Description("The multiplier applied to card costs.")]
        [DefaultValue(1f)]
        public float Multiplier
        {
            get
            {
                return _Multiplier;
            }
            set
            {
                _Multiplier = value;
            }
        }

        #endregion
    }
}
