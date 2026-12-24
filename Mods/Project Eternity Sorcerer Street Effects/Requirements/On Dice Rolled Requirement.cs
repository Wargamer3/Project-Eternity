using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Activates for every creature of the board when a player rolls the dice.
    /// </summary>
    public sealed class OnDiceRolledRequirement : SorcererStreetRequirement
    {
        public OnDiceRolledRequirement()
            : this(null)
        {
        }

        public OnDiceRolledRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street On Dice Rolled", Params)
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
            return new OnDiceRolledRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
