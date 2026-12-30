using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The nearest shut door within 10 feet stays locked while the spell lasts. Only its user opens it.
    public sealed class SpellLocksDoorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Locks Door";

        public SpellLocksDoorEffect()
            : base(Name, false)
        {
        }

        public SpellLocksDoorEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.ListDeed.Add(new SpellDoorLock());
            return "Locks a door";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellLocksDoorEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
