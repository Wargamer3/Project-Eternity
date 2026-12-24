using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Gains gold each time a creature is destroyed, whoever destroys it.
    public sealed class GainGoldOnCreatureDeathEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Gain Gold On Creature Death";

        private int _Gold;

        public GainGoldOnCreatureDeathEffect()
            : base(Name, false)
        {
        }

        public GainGoldOnCreatureDeathEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public GainGoldOnCreatureDeathEffect(SorcererStreetBattleParams Params, int Gold)
            : base(Name, false, Params)
        {
            _Gold = Gold;
        }

        protected override void Load(BinaryReader BR)
        {
            _Gold = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Gold);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).CreatureDeathReward = _Gold;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new GainGoldOnCreatureDeathEffect(Params, _Gold);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GainGoldOnCreatureDeathEffect SourceEffect = (GainGoldOnCreatureDeathEffect)Copy;
            _Gold = SourceEffect._Gold;
        }

        #region Properties

        [Category("Effects")]
        [Description("The gold gained for each destroyed creature.")]
        [DefaultValue(0)]
        public int Gold
        {
            get
            {
                return _Gold;
            }
            set
            {
                _Gold = value;
            }
        }

        #endregion
    }
}
