using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell can be cast at a section of a spell's barrier instead of a creature, as one that disintegrates a wall of force or a burst of acid on a wall of
    // ice: a spell attack rolls against the section's AC, and a barrier takes the damage of a failed save (BarrierSpellCast). Added at the Spell Cast moment.
    public sealed class SpellTargetsBarrierSectionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Targets Barrier Sections";

        public SpellTargetsBarrierSectionsEffect()
            : base(Name, false)
        {
        }

        public SpellTargetsBarrierSectionsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.CanTargetBarrierSection = true;

            return "Targets barrier sections";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTargetsBarrierSectionsEffect NewEffect = new SpellTargetsBarrierSectionsEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
