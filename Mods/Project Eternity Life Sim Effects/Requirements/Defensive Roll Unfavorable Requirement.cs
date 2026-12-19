using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the roll goes against the character: an attack that hits it, or a save it fails.
    public sealed class DefensiveRollUnfavorableRequirement : LifeSimRequirement
    {
        public DefensiveRollUnfavorableRequirement()
            : this(null)
        {
        }

        public DefensiveRollUnfavorableRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Defensive Roll Unfavorable", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            LifeSimDefensiveRollContext RollContext = Params.DefensiveRollContext;
            if (RollContext.RollKind == DefensiveRollKinds.Attack)
            {
                return RollContext.Degree >= StrikeDegree.Success;
            }

            return RollContext.Degree <= StrikeDegree.Failure;
        }

        public override BaseSkillRequirement Copy()
        {
            DefensiveRollUnfavorableRequirement NewRequirement = new DefensiveRollUnfavorableRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
