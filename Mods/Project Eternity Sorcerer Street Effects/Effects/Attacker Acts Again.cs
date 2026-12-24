using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AttackerActsAgainEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Attacker Acts Again";

        public AttackerActsAgainEffect()
            : this(null)
        {
        }

        public AttackerActsAgainEffect(SorcererStreetBattleParams Params)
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
            return Params.Map != null && Params.Map.ActiveSpellInvasion == null;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalContext.AttackerActsAgain = true;
            return "Attacker Acts Again";
        }

        protected override BaseEffect DoCopy()
        {
            return new AttackerActsAgainEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
