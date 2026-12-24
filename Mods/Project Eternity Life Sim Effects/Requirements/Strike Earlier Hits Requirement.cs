using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid on the damage of a Strike when that many Strikes of the attacker already hit the target since its turn started: 0 for the first hit of the round. Checked at the
    // Before Strike Damage moment.
    public sealed class StrikeEarlierHitsRequirement : LifeSimRequirement
    {
        private byte _EarlierHits = 0;

        public StrikeEarlierHitsRequirement()
            : this(null)
        {
        }

        public StrikeEarlierHitsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Earlier Hits", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _EarlierHits = (byte)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_EarlierHits);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.EarlierHitsOnTarget == _EarlierHits;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeEarlierHitsRequirement NewRequirement = new StrikeEarlierHitsRequirement(Params);
            NewRequirement._EarlierHits = _EarlierHits;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeEarlierHitsRequirement CopyRequirement = (StrikeEarlierHitsRequirement)Copy;
            _EarlierHits = CopyRequirement._EarlierHits;
        }

        #region Properties

        [Category("Strike")]
        [Description("How many Strikes hit the target before this one.")]
        [DefaultValue(0)]
        public byte EarlierHits
        {
            get
            {
                return _EarlierHits;
            }
            set
            {
                _EarlierHits = value;
            }
        }

        #endregion
    }
}
