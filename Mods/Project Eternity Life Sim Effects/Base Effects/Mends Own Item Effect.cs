using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The thing the character carries that just broke works again. Runs as it breaks (Own Item Breaks).
    public sealed class MendsOwnItemEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Mends Own Item";

        public MendsOwnItemEffect()
            : base(Name, false)
        {
        }

        public MendsOwnItemEffect(LifeSimCharacterParams Params)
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

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            foreach (Item BrokenItem in BrokenItems.GetBrokenItems(Self))
            {
                BrokenItem.Mend();
                Params.BattleContext.Fight.Report(new CombatLogLine().AddCombatant(Self).AddText(" mends " + BrokenItem.Name + "."));
                return "Mended";
            }

            return "Nothing broken";
        }

        protected override BaseEffect DoCopy()
        {
            return new MendsOwnItemEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
