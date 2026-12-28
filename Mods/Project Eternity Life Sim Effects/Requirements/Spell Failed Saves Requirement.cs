using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when at least that many creatures failed their save against the spell, or against the one this action goes on with, as fates that clash only once two are
    // caught.
    public sealed class SpellFailedSavesRequirement : LifeSimRequirement
    {
        private int _MinimumCount = 2;

        public SpellFailedSavesRequirement()
            : this(null)
        {
        }

        public SpellFailedSavesRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Failed Saves", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumCount = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumCount);
        }

        public override bool CanActivatePassive()
        {
            ActiveSpell SavedSpell = Params.SpellCastContext.GetGivingSpell();
            if (SavedSpell == null)
            {
                SavedSpell = Params.SpellCastContext.LastingSpell;
            }

            return SavedSpell.CountSaveResults("Failure") >= _MinimumCount;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellFailedSavesRequirement NewRequirement = new SpellFailedSavesRequirement(Params);
            NewRequirement._MinimumCount = _MinimumCount;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellFailedSavesRequirement CopyRequirement = (SpellFailedSavesRequirement)Copy;
            _MinimumCount = CopyRequirement._MinimumCount;
        }

        #region Properties

        [Category("Save")]
        [Description("How many creatures must have failed.")]
        [DefaultValue(2)]
        public int MinimumCount
        {
            get
            {
                return _MinimumCount;
            }

            set
            {
                _MinimumCount = value;
            }
        }

        #endregion
    }
}
