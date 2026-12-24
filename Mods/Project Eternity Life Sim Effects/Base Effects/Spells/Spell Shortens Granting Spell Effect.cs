using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Using the action takes time from the spell that grants it, as an hour of a whistle. Runs at the Spell Cast moment of a spell that the Spell Grants Action effect of
    // another one grants, without its EndsWhenCast.
    public sealed class SpellShortensGrantingSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shortens Granting Spell";

        private int _Rounds = 0;

        public SpellShortensGrantingSpellEffect()
            : base(Name, false)
        {
        }

        public SpellShortensGrantingSpellEffect(LifeSimCharacterParams Params)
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
            if (Params.SpellCastContext.GrantingSpell == null)
            {
                return "Not granted by a spell";
            }

            Params.SpellCastContext.ListFollowUp.Add(new GrantingSpellShorteningFollowUp(_Rounds));
            return "Shortens its granting spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellShortensGrantingSpellEffect NewEffect = new SpellShortensGrantingSpellEffect(Params);
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellShortensGrantingSpellEffect CopyEffect = (SpellShortensGrantingSpellEffect)Copy;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Duration")]
        [Description("How many rounds it takes from the spell that grants it. An hour is 600 rounds.")]
        [DefaultValue(0)]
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
