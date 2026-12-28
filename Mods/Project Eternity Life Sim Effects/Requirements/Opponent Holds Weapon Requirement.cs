using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the opponent has a weapon or a shield in hand.
    public sealed class OpponentHoldsWeaponRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentHoldsWeaponRequirement()
            : this(null)
        {
        }

        public OpponentHoldsWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Holds Weapon", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            CharacterCombat Combat = Params.BattleContext.Opponent.Combat;
            bool HoldsSomething = Combat.GetHeldWeapons().Count > 0 || Combat.HeldShield != null;
            return HoldsSomething != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHoldsWeaponRequirement NewRequirement = new OpponentHoldsWeaponRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHoldsWeaponRequirement CopyRequirement = (OpponentHoldsWeaponRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when its hands must be empty.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
