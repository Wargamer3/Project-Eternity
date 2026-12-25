using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strikes of the spell that go together already used good fortune: nothing rerolls them. Runs at the Spell Cast moment.
    public sealed class SpellStrikesUseFortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strikes Use Fortune";

        public SpellStrikesUseFortuneEffect()
            : base(Name, false)
        {
        }

        public SpellStrikesUseFortuneEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.StrikeGroup.UsesFortune = true;
            return "Good fortune";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikesUseFortuneEffect NewEffect = new SpellStrikesUseFortuneEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
