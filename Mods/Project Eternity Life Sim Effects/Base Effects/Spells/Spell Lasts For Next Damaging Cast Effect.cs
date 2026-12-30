using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends for a creature it affects once that creature casts a spell that deals damage or restores Hit Points. Added at the Spell Cast moment.
    public sealed class SpellLastsForNextDamagingCastEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasts For Next Damaging Cast";

        public SpellLastsForNextDamagingCastEffect()
            : base(Name, false)
        {
        }

        public SpellLastsForNextDamagingCastEffect(LifeSimCharacterParams Params)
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
            LastingSpell.EndsAfterDamagingCast = true;
            return "Lasts for the next damaging spell";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellLastsForNextDamagingCastEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
