using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacks of the character's body that have one of these names get better, its fist included: larger dice, other traits, a longer range. The attacks themselves
    // come from what gives them (Unarmed Attack), before or after this.
    public sealed class UnlockableUnarmedAttackImprovement : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Unarmed Attack Improvement";

        private string _AttackNames = "Jaws";
        private string _DamageDice = "";
        private string _AddedTraitPaths = "";
        private string _LostTraitPaths = "";
        private int _RangeFeet = 0;

        public UnlockableUnarmedAttackImprovement()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.UnarmedAttacks.AddImprovement(new UnarmedAttackImprovement(_AttackNames, _DamageDice, _AddedTraitPaths, _LostTraitPaths, _RangeFeet));
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_AttackNames);
            BW.Write(_DamageDice);
            BW.Write(_AddedTraitPaths);
            BW.Write(_LostTraitPaths);
            BW.Write(_RangeFeet);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableUnarmedAttackImprovement NewUnlockable = new UnlockableUnarmedAttackImprovement();
            NewUnlockable._AttackNames = _AttackNames;
            NewUnlockable._DamageDice = _DamageDice;
            NewUnlockable._AddedTraitPaths = _AddedTraitPaths;
            NewUnlockable._LostTraitPaths = _LostTraitPaths;
            NewUnlockable._RangeFeet = _RangeFeet;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableUnarmedAttackImprovement NewUnlockable = new UnlockableUnarmedAttackImprovement();
            NewUnlockable._AttackNames = BR.ReadString();
            NewUnlockable._DamageDice = BR.ReadString();
            NewUnlockable._AddedTraitPaths = BR.ReadString();
            NewUnlockable._LostTraitPaths = BR.ReadString();
            NewUnlockable._RangeFeet = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Attack")]
        [Description("The names of the attacks, separated by |, such as Claw|Claws.")]
        [DefaultValue("Jaws")]
        public string AttackNames
        {
            get
            {
                return _AttackNames;
            }

            set
            {
                _AttackNames = value;
            }
        }

        [Category("Improvement")]
        [Description("The damage dice they deal at least, such as 1d8. Empty to leave them as they are.")]
        [DefaultValue("")]
        public string DamageDice
        {
            get
            {
                return _DamageDice;
            }

            set
            {
                _DamageDice = value;
            }
        }

        [Category("Improvement")]
        [Description("Paths of the traits they gain, under Life Sim/Traits, separated by |.")]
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

        [Category("Improvement")]
        [Description("Paths of the traits they lose, separated by |.")]
        [DefaultValue("")]
        public string LostTraitPaths
        {
            get
            {
                return _LostTraitPaths;
            }

            set
            {
                _LostTraitPaths = value;
            }
        }

        [Category("Improvement")]
        [Description("The range they have instead, for attacks made from afar. 0 to leave it as it is.")]
        [DefaultValue(0)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        #endregion
    }
}
