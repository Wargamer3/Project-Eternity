using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Outside of a fight, the character changes the spells of the slots it has not cast yet for those planned in them, for some minutes a slot.
    /// </summary>
    public sealed class SubstitutePreparedSpellsEffect : ActionEffect
    {
        private int _MinutesPerSlot = 10;

        public SubstitutePreparedSpellsEffect()
            : base("Substitute Prepared Spells")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return Params.Owner.Combat.PreparedSlots.CountPlannedChanges() > 0 && Params.Owner.TimedActivity.CanBegin();
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.Owner.TimedActivity.Begin(new SpellSubstitutionActivity(_MinutesPerSlot * Params.Owner.Combat.PreparedSlots.CountPlannedChanges()));
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_MinutesPerSlot);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new SubstitutePreparedSpellsEffect { _MinutesPerSlot = BR.ReadInt32() };
        }

        #region Properties

        [Category("Settings")]
        [Description("Minutes of exploration time for each slot whose spell changes.")]
        [DefaultValue(10)]
        public int MinutesPerSlot
        {
            get
            {
                return _MinutesPerSlot;
            }

            set
            {
                _MinutesPerSlot = value;
            }
        }

        #endregion
    }
}
