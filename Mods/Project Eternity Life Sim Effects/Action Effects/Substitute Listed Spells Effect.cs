using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Outside of a fight, the character changes the spells of the slots it has not cast yet for the listed ones it planned in them, for some minutes a slot.
    /// </summary>
    public sealed class SubstituteListedSpellsEffect : ActionEffect
    {
        private int _MinutesPerSlot = 10;
        private string _SpellPaths = "";

        public SubstituteListedSpellsEffect()
            : base("Substitute Listed Spells")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return Params.Owner.Combat.PreparedSlots.CountPlannedChanges(GetSpellPaths()) > 0 && Params.Owner.TimedActivity.CanBegin();
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            List<string> ListSpellPath = GetSpellPaths();
            int Minutes = _MinutesPerSlot * Params.Owner.Combat.PreparedSlots.CountPlannedChanges(ListSpellPath);
            Params.Owner.TimedActivity.Begin(new ListedSpellSubstitutionActivity(Minutes, ListSpellPath));
        }

        private List<string> GetSpellPaths()
        {
            return new List<string>(_SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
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
            BW.Write(_SpellPaths);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new SubstituteListedSpellsEffect { _MinutesPerSlot = BR.ReadInt32(), _SpellPaths = BR.ReadString() };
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

        [Category("Settings")]
        [Description("Paths of the spells the slots can change for, under Life Sim/Spells, without the extension, separated by |.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }

            set
            {
                _SpellPaths = value;
            }
        }

        #endregion
    }
}
