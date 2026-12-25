using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments about a check, valid when the creature it was made against was off-guard, before what the check did to it.
    public sealed class CheckOpponentWasOffGuardRequirement : LifeSimRequirement
    {
        public CheckOpponentWasOffGuardRequirement()
            : this(null)
        {
        }

        public CheckOpponentWasOffGuardRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Opponent Was Off-Guard", Params)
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
            return Params.SpellCastContext.Trigger.Check.WasOpponentOffGuard;
        }

        public override BaseSkillRequirement Copy()
        {
            CheckOpponentWasOffGuardRequirement NewRequirement = new CheckOpponentWasOffGuardRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
