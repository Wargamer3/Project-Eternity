using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // As a spell is cast, valid when the character knows it too, from its repertoire or among those it prepares.
    public sealed class TriggeringSpellKnownRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public TriggeringSpellKnownRequirement()
            : this(null)
        {
        }

        public TriggeringSpellKnownRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Spell Known", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            TriggeringSpell SeenSpell = Params.SpellCastContext.Trigger.Spell;
            return Params.BattleContext.Self.Spells.Knows(SeenSpell.CastSpell.RelativePath) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringSpellKnownRequirement NewRequirement = new TriggeringSpellKnownRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringSpellKnownRequirement CopyRequirement = (TriggeringSpellKnownRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Spell")]
        [Description("Valid when it doesn't know it instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
