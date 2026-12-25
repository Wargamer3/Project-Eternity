using System;
using System.Collections.Generic;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An unarmed attack made like that of a creature, under a name of its own and with more traits, as nails a patron turned into claws. The traits mark it for the effects that
    // act on that attack alone.
    public sealed class UnlockableNamedUnarmedAttack : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Named Unarmed Attack";

        private string _AttackName = "";
        private string _WeaponPath = "";
        private string _AddedTraitPaths = "";

        public UnlockableNamedUnarmedAttack()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            List<string> ListAddedTraitPath = new List<string>(_AddedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Params.Owner.GrantNaturalAttack(new NaturalAttack(_AttackName, _WeaponPath, ListAddedTraitPath));
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_AttackName);
            BW.Write(_WeaponPath);
            BW.Write(_AddedTraitPaths);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableNamedUnarmedAttack NewUnlockable = new UnlockableNamedUnarmedAttack();
            NewUnlockable._AttackName = _AttackName;
            NewUnlockable._WeaponPath = _WeaponPath;
            NewUnlockable._AddedTraitPaths = _AddedTraitPaths;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableNamedUnarmedAttack NewUnlockable = new UnlockableNamedUnarmedAttack();
            NewUnlockable._AttackName = BR.ReadString();
            NewUnlockable._WeaponPath = BR.ReadString();
            NewUnlockable._AddedTraitPaths = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Unarmed Attack")]
        [Description("The name of the attack, as Eldritch Nails.")]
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
        [Description("Weapon path relative to Life Sim/Weapons, without the file extension, whose damage, group and traits the attack has.")]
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

        [Category("Unarmed Attack")]
        [Description("Trait paths the attack has over those of the weapon, separated by |.")]
        [DefaultValue("")]
        public string AddedTraitPaths
        {
            get
            {
                return _AddedTraitPaths;
            }

            set
            {
                _AddedTraitPaths = value;
            }
        }

        #endregion
    }
}
