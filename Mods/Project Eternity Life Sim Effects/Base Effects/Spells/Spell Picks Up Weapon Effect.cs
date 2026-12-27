using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once its moves are made, the user of the spell picks up the nearest weapon that lies within its reach, if it has a hand for it. Runs at the Spell Cast moment.
    public sealed class SpellPicksUpWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Picks Up Weapon";

        public SpellPicksUpWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellPicksUpWeaponEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellWeaponPickUpFollowUp());
            return "Picks up a weapon";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellPicksUpWeaponEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
