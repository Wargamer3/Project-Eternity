using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when at least that many Strikes of the attacker hit the target during its own turn, this one included. Checked once the Strike hit.
    public sealed class StrikeHitsThisTurnRequirement : LifeSimRequirement
    {
        private int _MinimumHits = 2;
        private bool _RangedOnly = false;

        public StrikeHitsThisTurnRequirement()
            : this(null)
        {
        }

        public StrikeHitsThisTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Hits This Turn", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumHits = BR.ReadInt32();
            _RangedOnly = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumHits);
            BW.Write(_RangedOnly);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Striker = Params.BattleContext.Self;
            OverworldEncounter Encounter = Striker.Combat.CombatEncounter;
            return Encounter != null && Encounter.Fight.Acting == Striker && Striker.Combat.RoundStrikes.GetHits(Params.BattleContext.Opponent, _RangedOnly) >= _MinimumHits;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeHitsThisTurnRequirement NewRequirement = new StrikeHitsThisTurnRequirement(Params);
            NewRequirement._MinimumHits = _MinimumHits;
            NewRequirement._RangedOnly = _RangedOnly;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeHitsThisTurnRequirement CopyRequirement = (StrikeHitsThisTurnRequirement)Copy;
            _MinimumHits = CopyRequirement._MinimumHits;
            _RangedOnly = CopyRequirement._RangedOnly;
        }

        #region Properties

        [Category("Strike")]
        [Description("How many Strikes hit the target, this one included.")]
        [DefaultValue(2)]
        public int MinimumHits
        {
            get
            {
                return _MinimumHits;
            }
            set
            {
                _MinimumHits = value;
            }
        }

        [Category("Strike")]
        [Description("Only ranged Strikes count.")]
        [DefaultValue(false)]
        public bool RangedOnly
        {
            get
            {
                return _RangedOnly;
            }
            set
            {
                _RangedOnly = value;
            }
        }

        #endregion
    }
}
