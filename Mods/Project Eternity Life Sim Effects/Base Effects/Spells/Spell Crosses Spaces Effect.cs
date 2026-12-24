using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once each round, the creatures the spell affects can pass through the space of one enemy as they Stride or Fly, without ending their move there. What the spell then does to
    // that enemy is at the Spell Space Crossed moment.
    public sealed class SpellCrossesSpacesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Crosses Spaces";

        public SpellCrossesSpacesEffect()
            : base(Name, false)
        {
        }

        public SpellCrossesSpacesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.CrossesSpaces = true;

            return "Crosses spaces";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCrossesSpacesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
