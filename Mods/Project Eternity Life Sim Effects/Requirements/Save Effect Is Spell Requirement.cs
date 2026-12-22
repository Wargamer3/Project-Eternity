using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to a save, valid when the effect saved against is a spell, or isn't one when IsSpell is false.
    public sealed class SaveEffectIsSpellRequirement : LifeSimRequirement
    {
        private bool _IsSpell = true;

        public SaveEffectIsSpellRequirement()
            : this(null)
        {
        }

        public SaveEffectIsSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Effect Is Spell", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IsSpell = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_IsSpell);
        }

        public override bool CanActivatePassive()
        {
            return (Params.SaveContext.Save.Effect.Spell != null) == _IsSpell;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveEffectIsSpellRequirement NewRequirement = new SaveEffectIsSpellRequirement(Params);

            NewRequirement._IsSpell = _IsSpell;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveEffectIsSpellRequirement CopyRequirement = (SaveEffectIsSpellRequirement)Copy;

            _IsSpell = CopyRequirement._IsSpell;
        }

        #region Properties

        [Category("Save")]
        [Description("True when the effect must be a spell, false when it must not.")]
        [DefaultValue(true)]
        public bool IsSpell
        {
            get
            {
                return _IsSpell;
            }
            set
            {
                _IsSpell = value;
            }
        }

        #endregion
    }
}
