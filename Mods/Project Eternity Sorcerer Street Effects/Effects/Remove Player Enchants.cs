using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RemovePlayerEnchantsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Remove Player Enchants";

        public RemovePlayerEnchantsEffect()
            : this(null)
        {
        }

        public RemovePlayerEnchantsEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            return Params.AIEffectPreview.SpellContext != null;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            foreach (Player EnchantedPlayer in Params.Map.ListPlayer)
            {
                EnchantedPlayer.Enchant = null;
                EnchantedPlayer.ClearAbilities();
            }

            return "Erase";
        }

        protected override BaseEffect DoCopy()
        {
            return new RemovePlayerEnchantsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
