using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // From now on, the spells of the spell user start from the image one of its spells keeps in the fight, except those around their user. Used again, they start from the
    // spell user itself. Added at the Spell Cast moment.
    public sealed class SpellCastsFromImageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Casts From Image";

        public SpellCastsFromImageEffect()
            : base(Name, false)
        {
        }

        public SpellCastsFromImageEffect(LifeSimCharacterParams Params)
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
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellCastingImageFollowUp());
            return "Casts from the image";
        }
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCastsFromImageEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
