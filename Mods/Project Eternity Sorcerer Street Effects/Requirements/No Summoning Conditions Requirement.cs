using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class NoSummoningConditionsRequirement : SorcererStreetRequirement
    {

        public NoSummoningConditionsRequirement()
            : this(null)
        {
        }

        public NoSummoningConditionsRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street No Summoning Conditions", Params)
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
            CreatureCard TargetCreature = Params.GlobalContext.SelfCreature.Creature;
            return TargetCreature.DicTerrainRequiement.Count == 0 && TargetCreature.DiscardCardRequired == 0;
        }

        public override BaseSkillRequirement Copy()
        {
            NoSummoningConditionsRequirement NewRequirement = new NoSummoningConditionsRequirement(Params);
            NewRequirement.CopyMembers(this);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
