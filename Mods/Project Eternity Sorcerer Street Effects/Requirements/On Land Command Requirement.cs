using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Activates when the owner of the land raises its level or changes its element with a territory command.
    /// </summary>
    public sealed class OnLandCommandRequirement : SorcererStreetRequirement
    {
        public OnLandCommandRequirement()
            : this(null)
        {
        }

        public OnLandCommandRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street On Land Command", Params)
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
            return new OnLandCommandRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
