using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sets how long the spell lasts, for a cast that changes its duration, such as an amp that makes it last 1 minute. Added at the Spell Cast moment.
    public sealed class SpellDurationEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Duration";

        private int _Rounds = 10;

        public SpellDurationEffect()
            : base(Name, false)
        {
        }

        public SpellDurationEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.RoundsLeft = _Rounds;
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDurationEffect NewEffect = new SpellDurationEffect(Params);
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDurationEffect CopyEffect = (SpellDurationEffect)Copy;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Duration")]
        [Description("How many of its user's turns the spell lasts in an encounter, as 10 for 1 minute.")]
        [DefaultValue(10)]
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
