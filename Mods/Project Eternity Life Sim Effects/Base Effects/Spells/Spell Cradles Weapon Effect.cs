using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon the user of the spell chose (Spell Offers Own Items) leaves its hand and floats beside it while the spell lasts. It falls when the spell ends.
    public sealed class SpellCradlesWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Cradles Weapon";

        public SpellCradlesWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellCradlesWeaponEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellWeaponCradleFollowUp());
            return "Moves an item";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCradlesWeaponEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
