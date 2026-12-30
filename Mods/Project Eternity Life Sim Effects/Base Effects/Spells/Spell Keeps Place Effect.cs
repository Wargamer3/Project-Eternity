using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell remembers where its user stands as it is cast, for an action it grants to bring it back there (Spell Returns To Kept Place).
    public sealed class SpellKeepsPlaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Place";

        public SpellKeepsPlaceEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsPlaceEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.KeptPlace = FramedPoint.GetPlaceOf(LastingSpell.SpellUser);
            return "Keeps a place";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellKeepsPlaceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
