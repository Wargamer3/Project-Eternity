using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Activates when cards are discarded to pay for the creature, before it goes to the board or to battle.
    /// </summary>
    public sealed class OnDiscardRequirement : SorcererStreetRequirement
    {
        public OnDiscardRequirement()
            : this(null)
        {
        }

        public OnDiscardRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street On Discard", Params)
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
            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new OnDiscardRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
