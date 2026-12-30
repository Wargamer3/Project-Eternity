using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user takes another of the battle forms of the polymorph spell it is under, when that spell offered several. The spell goes on for the time it had left. Added at
    // the Spell Cast moment of an action.
    public sealed class SpellChangesBattleFormEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Changes Battle Form";

        private int _LostRounds = 1;

        public SpellChangesBattleFormEffect()
            : base(Name, false)
        {
        }

        public SpellChangesBattleFormEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LostRounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LostRounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell FormSpell = SpellCastContext.LastingSpell.SpellUser.ActiveSpells.GetPolymorphSpell();
            SpellCastContext.NeedsCastChoice = true;
            if (FormSpell == null || FormSpell.Form == null)
            {
                return "No battle form";
            }

            foreach (string FormOption in SpellLastingOptions.GetOptions(Params, FormSpell))
            {
                if (FormOption != FormSpell.Choice)
                {
                    SpellCastContext.ListCastChoice.Add(FormOption);
                }
            }

            if (SpellCastContext.ListCastChoice.Contains(SpellCastContext.Choice))
            {
                SpellCastContext.ListFollowUp.Add(new SpellOptionChangeFollowUp(FormSpell, SpellCastContext.Choice, _LostRounds));
            }

            return "Changes form";
        }

        protected override BaseEffect DoCopy()
        {
            SpellChangesBattleFormEffect NewEffect = new SpellChangesBattleFormEffect(Params);
            NewEffect._LostRounds = _LostRounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellChangesBattleFormEffect CopyEffect = (SpellChangesBattleFormEffect)Copy;
            _LostRounds = CopyEffect._LostRounds;
        }

        #region Properties

        [Category("Options")]
        [Description("The rounds the change costs the spell.")]
        [DefaultValue(1)]
        public int LostRounds
        {
            get
            {
                return _LostRounds;
            }

            set
            {
                _LostRounds = value;
            }
        }

        #endregion
    }
}
