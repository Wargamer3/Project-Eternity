using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One barrier rises in the middle of each area the cast places, as two trees and the ground they shade, and its user places only the areas. Added at the Spell Cast
    // moment after the barrier.
    public sealed class SpellBarrierStandsInAreasEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier Stands In Areas";

        public SpellBarrierStandsInAreasEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierStandsInAreasEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Barrier.StandsInAreas = true;
            return "One barrier in each area";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellBarrierStandsInAreasEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
