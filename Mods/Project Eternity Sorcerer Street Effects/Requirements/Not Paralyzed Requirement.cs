using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetNotParalyzedRequirement : SorcererStreetRequirement
    {
        public SorcererStreetNotParalyzedRequirement()
            : this(null)
        {
        }

        public SorcererStreetNotParalyzedRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Not Paralyzed", Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override bool CanActivatePassive()
        {
            return !SorcererStreetBattleContext.IsBattleParalyzed(Params.GlobalContext.SelfCreature);
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetNotParalyzedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
