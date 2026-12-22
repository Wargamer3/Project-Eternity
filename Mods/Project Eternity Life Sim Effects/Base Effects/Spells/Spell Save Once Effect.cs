using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature saves against the spell only once: its result holds each time the spell acts on it again, without another roll, as one that walks back into an aura.
    public sealed class SpellSaveOnceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Save Once";

        public SpellSaveOnceEffect()
            : base(Name, false)
        {
        }

        public SpellSaveOnceEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.KeepsSaveResults = true;
            return "Saves once";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellSaveOnceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
