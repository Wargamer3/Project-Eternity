using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lasting spell loses some of the time it has left, as a body of glass that chips. It ends when none is left. Runs at any moment of the lasting spell.
    public sealed class SpellLosesDurationEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Loses Duration";

        private int _Rounds = 10;

        public SpellLosesDurationEffect()
            : base(Name, false)
        {
        }

        public SpellLosesDurationEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (!LastingSpell.SpellUser.ActiveSpells.IsLasting(LastingSpell))
            {
                return "Already over";
            }

            LastingSpell.RoundsLeft -= _Rounds;
            if (LastingSpell.RoundsLeft <= 0)
            {
                LastingSpell.SpellUser.ActiveSpells.EndSpell(LastingSpell);
            }

            return "Loses " + _Rounds + " rounds";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLosesDurationEffect NewEffect = new SpellLosesDurationEffect(Params);
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLosesDurationEffect CopyEffect = (SpellLosesDurationEffect)Copy;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Effects")]
        [Description("How many rounds it loses. A minute is 10 rounds.")]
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
