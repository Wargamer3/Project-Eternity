using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion of the spell user that is beside it teleports along with it, to a free space beside where it appears. Runs at the Spell Cast moment, with Spell Teleport.
    public sealed class SpellTeleportCompanionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Teleport Companion";

        public SpellTeleportCompanionEffect()
            : base(Name, false)
        {
        }

        public SpellTeleportCompanionEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Teleport.BringsCompanion = true;
            return "Brings the companion";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTeleportCompanionEffect NewEffect = new SpellTeleportCompanionEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
