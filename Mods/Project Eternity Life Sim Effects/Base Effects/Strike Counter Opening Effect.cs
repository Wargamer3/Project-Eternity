using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacker who hit the character leaves an opening: the character can Strike it back with the weapon of its stance that has this trait.
    public sealed class StrikeCounterOpeningEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Counter Opening";

        public StrikeCounterOpeningEffect()
            : base(Name, false)
        {
        }

        public StrikeCounterOpeningEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter Defender = Params.BattleContext.Self;
            PlayerCharacter Attacker = Params.BattleContext.Opponent;
            int Ends = 1;
            if (Params.BattleContext.Fight.Acting == Defender)
            {
                Ends = 2;
            }

            Attacker.Combat.GrantStrikeOpening(Defender, Defender, Ends, true, Params.BattleContext.TraitWeapon);

            return "Strike opening against " + Attacker.Name;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeCounterOpeningEffect NewEffect = new StrikeCounterOpeningEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
