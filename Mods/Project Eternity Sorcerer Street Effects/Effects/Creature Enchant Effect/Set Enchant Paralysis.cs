using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetEnchantParalysisEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Enchant Paralysis";

        public SetEnchantParalysisEffect()
            : base(Name, false)
        {
        }

        public SetEnchantParalysisEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.ApplyEnchantParalysis();
            return "Paralysis";
        }

        protected override BaseEffect DoCopy()
        {
            return new SetEnchantParalysisEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
