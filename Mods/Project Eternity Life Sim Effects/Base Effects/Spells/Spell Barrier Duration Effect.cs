using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The barrier of the spell falls after a few rounds, as the spell user's turn starts, even when the spell lasts longer. Added after the Spell Barrier effect.
    public sealed class SpellBarrierDurationEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier Duration";

        private int _Rounds = 1;

        public SpellBarrierDurationEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierDurationEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Barrier.DurationRounds = _Rounds;

            return "Barrier duration";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarrierDurationEffect NewEffect = new SpellBarrierDurationEffect(Params);

            NewEffect._Rounds = _Rounds;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarrierDurationEffect CopyEffect = (SpellBarrierDurationEffect)Copy;

            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Barrier")]
        [Description("How many rounds the barrier stands.")]
        [DefaultValue(1)]
        public int Rounds
        {
            get
            {
                return _Rounds;
            }
            set
            {
                _Rounds = value;
            }
        }

        #endregion
    }
}
