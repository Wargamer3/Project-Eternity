using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeCreatureMoveDistanceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Change Creature Move Distance";

        private int _Distance = 1;

        public ChangeCreatureMoveDistanceEffect()
            : this(null)
        {
        }

        public ChangeCreatureMoveDistanceEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Distance = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Distance);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).MoveDistance = _Distance;
            return "Can move " + _Distance + " lands";
        }

        protected override BaseEffect DoCopy()
        {
            ChangeCreatureMoveDistanceEffect NewEffect = new ChangeCreatureMoveDistanceEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeCreatureMoveDistanceEffect SourceEffect = (ChangeCreatureMoveDistanceEffect)Copy;
            _Distance = SourceEffect._Distance;
        }

        #region Properties

        [Category("Effects")]
        [Description("Number of lands the creature can cross with the creature movement territory command.")]
        [DefaultValue(1)]
        public int Distance
        {
            get
            {
                return _Distance;
            }
            set
            {
                _Distance = value;
            }
        }

        #endregion
    }
}
