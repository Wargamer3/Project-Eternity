using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Casting the spell again ends its earlier cast, wherever it was.
    public sealed class SpellEndsEarlierCastEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends Earlier Cast";

        public SpellEndsEarlierCastEffect()
            : base(Name, false)
        {
        }

        public SpellEndsEarlierCastEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.EndsEarlierCast = true;
            return "Ends the earlier cast";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellEndsEarlierCastEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
