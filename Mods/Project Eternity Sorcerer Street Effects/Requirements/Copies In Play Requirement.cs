using System;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Enough copies of the creature are on the board, whoever owns them.
    /// </summary>
    public sealed class CopiesInPlayRequirement : SorcererStreetRequirement
    {
        private int _MinimumCopies = 2;

        public CopiesInPlayRequirement()
            : this(null)
        {
        }

        public CopiesInPlayRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Copies In Play", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumCopies = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumCopies);
        }

        public override bool CanActivatePassive()
        {
            return CountCopies(Params.GlobalContext.ListSummonedCreature, Params.GlobalContext.SelfCreature.Creature) >= _MinimumCopies;
        }

        public static int CountCopies(List<TerrainSorcererStreet> ListSummonedCreature, CreatureCard CopiedCreature)
        {
            int CopyCount = 0;
            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                if (string.Equals(Territory.DefendingCreature.Path, CopiedCreature.Path, StringComparison.OrdinalIgnoreCase))
                {
                    CopyCount++;
                }
            }

            return CopyCount;
        }

        public override BaseSkillRequirement Copy()
        {
            CopiesInPlayRequirement NewRequirement = new CopiesInPlayRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CopiesInPlayRequirement Source = (CopiesInPlayRequirement)Copy;
            _MinimumCopies = Source._MinimumCopies;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The number of copies that must be in play.")]
        [DefaultValue(2)]
        public int MinimumCopies
        {
            get
            {
                return _MinimumCopies;
            }
            set
            {
                _MinimumCopies = value;
            }
        }

        #endregion
    }
}
