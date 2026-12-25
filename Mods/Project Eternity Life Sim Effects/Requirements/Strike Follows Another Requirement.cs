using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the action that makes the Strike made another one before it.
    public sealed class StrikeFollowsAnotherRequirement : LifeSimRequirement
    {
        private bool _NeedsDamage = false;

        public StrikeFollowsAnotherRequirement()
            : this(null)
        {
        }

        public StrikeFollowsAnotherRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Follows Another", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NeedsDamage = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_NeedsDamage);
        }

        public override bool CanActivatePassive()
        {
            StrikeContext PreviousStrike = Params.BattleContext.Roll.PreviousSpellStrike;
            if (PreviousStrike == null)
            {
                return false;
            }

            return !_NeedsDamage || (PreviousStrike.Roll.DamageDealt > 0 && PreviousStrike.Target == Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeFollowsAnotherRequirement NewRequirement = new StrikeFollowsAnotherRequirement(Params);
            NewRequirement._NeedsDamage = _NeedsDamage;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeFollowsAnotherRequirement CopyRequirement = (StrikeFollowsAnotherRequirement)Copy;
            _NeedsDamage = CopyRequirement._NeedsDamage;
        }

        #region Properties

        [Category("Strike")]
        [Description("The earlier Strike must have dealt damage to the same creature.")]
        [DefaultValue(false)]
        public bool NeedsDamage
        {
            get
            {
                return _NeedsDamage;
            }
            set
            {
                _NeedsDamage = value;
            }
        }

        #endregion
    }
}
