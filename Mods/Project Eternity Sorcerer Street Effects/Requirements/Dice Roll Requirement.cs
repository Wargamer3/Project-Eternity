using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Compares the last roll of the dice, seen from a creature of the board.
    /// </summary>
    public sealed class DiceRollRequirement : SorcererStreetRequirement
    {
        public enum Rollers { CreatureOwner, Anyone }

        private Rollers _Roller = Rollers.CreatureOwner;
        private Operators.LogicOperators _LogicOperator = Operators.LogicOperators.LowerOrEqual;
        private int _Roll;

        public DiceRollRequirement()
            : this(null)
        {
        }

        public DiceRollRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Dice Roll", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Roller = (Rollers)BR.ReadByte();
            _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
            _Roll = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Roller);
            BW.Write((byte)_LogicOperator);
            BW.Write(_Roll);
        }

        public override bool CanActivatePassive()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            if (_Roller == Rollers.CreatureOwner && Context.SelfCreature.Owner != Context.OpponentCreature.Owner)
            {
                return false;
            }

            return Operators.CompareValue(_LogicOperator, Context.DiceRoll, _Roll);
        }

        public override BaseSkillRequirement Copy()
        {
            DiceRollRequirement NewRequirement = new DiceRollRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            DiceRollRequirement Source = (DiceRollRequirement)Copy;
            _Roller = Source._Roller;
            _LogicOperator = Source._LogicOperator;
            _Roll = Source._Roll;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The player who rolled the dice.")]
        [DefaultValue(Rollers.CreatureOwner)]
        public Rollers Roller
        {
            get
            {
                return _Roller;
            }
            set
            {
                _Roller = value;
            }
        }

        [Category("Requirement")]
        [Description("How the roll is compared.")]
        [DefaultValue(Operators.LogicOperators.LowerOrEqual)]
        public Operators.LogicOperators LogicOperator
        {
            get
            {
                return _LogicOperator;
            }
            set
            {
                _LogicOperator = value;
            }
        }

        [Category("Requirement")]
        [Description("The roll to compare with.")]
        [DefaultValue(0)]
        public int Roll
        {
            get
            {
                return _Roll;
            }
            set
            {
                _Roll = value;
            }
        }

        #endregion
    }
}
