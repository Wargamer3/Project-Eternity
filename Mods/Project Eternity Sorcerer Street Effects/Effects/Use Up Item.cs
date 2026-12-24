using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class UseUpItemEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Use Up Item";

        public UseUpItemEffect()
            : this(null)
        {
        }

        public UseUpItemEffect(SorcererStreetBattleParams Params)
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
            return Params.GlobalContext.SelfCreature.Item != null;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Item = null;
            return "Item Used";
        }

        protected override BaseEffect DoCopy()
        {
            return new UseUpItemEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
