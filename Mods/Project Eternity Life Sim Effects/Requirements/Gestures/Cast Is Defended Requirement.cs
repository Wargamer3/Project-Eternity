using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the creatures the cast reaches defend against it, with a save or with their AC against a spell attack, or when they don't. One whose user makes Strikes isn't
    // defended against: its Strikes are.
    public sealed class CastIsDefendedRequirement : LifeSimRequirement
    {
        private bool _IsDefended = true;

        public CastIsDefendedRequirement()
            : this(null)
        {
        }

        public CastIsDefendedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Cast Is Defended", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IsDefended = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_IsDefended);
        }

        public override bool CanActivatePassive()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            bool OnlyStrikes = SpellCastContext.Defense == Spell.Defenses.AC && !SpellCastContext.IsSpellAttack();
            bool HasDefense = SpellCastContext.Defense != Spell.Defenses.None && !OnlyStrikes;
            return HasDefense == _IsDefended;
        }

        public override BaseSkillRequirement Copy()
        {
            CastIsDefendedRequirement NewRequirement = new CastIsDefendedRequirement(Params);
            NewRequirement._IsDefended = _IsDefended;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CastIsDefendedRequirement CopyRequirement = (CastIsDefendedRequirement)Copy;
            _IsDefended = CopyRequirement._IsDefended;
        }

        #region Properties

        [Category("Cast")]
        [Description("True for a cast its targets defend against, false for the others.")]
        [DefaultValue(true)]
        public bool IsDefended
        {
            get
            {
                return _IsDefended;
            }
            set
            {
                _IsDefended = value;
            }
        }

        #endregion
    }
}
