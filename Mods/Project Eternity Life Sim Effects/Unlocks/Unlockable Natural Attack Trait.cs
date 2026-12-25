using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack of the character's body gains traits, as claws it can Trip with.
    public sealed class UnlockableNaturalAttackTrait : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Natural Attack Trait";

        private int _AttackNumber = 1;
        private string _TraitPaths = "";

        public UnlockableNaturalAttackTrait()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            List<NaturalAttack> ListAttack = Params.Owner.ListNaturalAttack;
            for (int A = 0; A < ListAttack.Count; A++)
            {
                if (_AttackNumber > 0 && A != _AttackNumber - 1)
                {
                    continue;
                }

                foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    ListAttack[A].GetWeapon().AddTrait(TraitPath);
                }
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_AttackNumber);
            BW.Write(_TraitPaths);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableNaturalAttackTrait NewUnlockable = new UnlockableNaturalAttackTrait();
            NewUnlockable._AttackNumber = _AttackNumber;
            NewUnlockable._TraitPaths = _TraitPaths;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableNaturalAttackTrait NewUnlockable = new UnlockableNaturalAttackTrait();
            NewUnlockable._AttackNumber = BR.ReadInt32();
            NewUnlockable._TraitPaths = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Attack")]
        [Description("Which of its attacks: 1 for the first. 0 for all of them.")]
        [DefaultValue(1)]
        public int AttackNumber
        {
            get
            {
                return _AttackNumber;
            }

            set
            {
                _AttackNumber = value;
            }
        }

        [Category("Attack")]
        [Description("Paths of the traits under Life Sim/Traits, separated by |.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
            }
        }

        #endregion
    }
}
