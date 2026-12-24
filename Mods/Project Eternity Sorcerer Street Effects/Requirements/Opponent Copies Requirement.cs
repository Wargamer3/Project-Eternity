using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The opponent's owner has several copies of the opponent in play.
    /// </summary>
    public sealed class OpponentCopiesRequirement : SorcererStreetRequirement
    {
        private int _MinimumCopies = 2;

        public OpponentCopiesRequirement()
            : this(null)
        {
        }

        public OpponentCopiesRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Opponent Copies", Params)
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
            BattleCreatureInfo Opponent = Params.GlobalContext.OpponentCreature;
            int CopyCount = 0;
            foreach (TerrainSorcererStreet Territory in Params.GlobalContext.ListSummonedCreature)
            {
                if (Territory.PlayerOwner == Opponent.Owner && Territory.DefendingCreature.Path == Opponent.Creature.Path)
                {
                    CopyCount++;
                }
            }

            return CopyCount >= _MinimumCopies;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentCopiesRequirement NewRequirement = new OpponentCopiesRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentCopiesRequirement Source = (OpponentCopiesRequirement)Copy;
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
