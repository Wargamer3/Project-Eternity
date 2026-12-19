using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack the character's body gives it, such as a wolf's jaws or a horse's hoof. Requirements read its name; its weapon gives the Strike.
    public class UnlockableUnarmedAttack : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Unarmed Attack";

        private string _AttackName = "";
        private string _WeaponPath = "";

        public UnlockableUnarmedAttack()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.GrantNaturalAttack(new NaturalAttack(_AttackName, _WeaponPath));
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_AttackName);
            BW.Write(_WeaponPath);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableUnarmedAttack { _AttackName = _AttackName, _WeaponPath = _WeaponPath };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableUnarmedAttack { _AttackName = BR.ReadString(), _WeaponPath = BR.ReadString() };
        }

        #region Properties

        [Category("Unarmed Attack")]
        [Description("Kind of attack, such as Jaws, Claw or Hoof. Requirements on a companion's attacks read this name.")]
        [DefaultValue("")]
        public string AttackName
        {
            get
            {
                return _AttackName;
            }

            set
            {
                _AttackName = value;
            }
        }

        [Category("Unarmed Attack")]
        [Description("Path of the weapon that makes the attack, relative to Life Sim/Weapons, without the file extension.")]
        [DefaultValue("")]
        public string WeaponPath
        {
            get
            {
                return _WeaponPath;
            }

            set
            {
                _WeaponPath = value;
            }
        }

        #endregion
    }
}
