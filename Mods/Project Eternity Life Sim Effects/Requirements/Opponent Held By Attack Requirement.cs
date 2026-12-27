using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character holds the opponent, grabbed or restrained, with an attack of one of these names, as its jaws.
    public sealed class OpponentHeldByAttackRequirement : LifeSimRequirement
    {
        private string _AttackNames = "Jaws";

        public OpponentHeldByAttackRequirement()
            : this(null)
        {
        }

        public OpponentHeldByAttackRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Held By Attack", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackNames = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_AttackNames);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            foreach (string AttackName in _AttackNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.BattleContext.Opponent.Combat.IsHeldByAttack(Params.BattleContext.Self, AttackName))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHeldByAttackRequirement NewRequirement = new OpponentHeldByAttackRequirement(Params);
            NewRequirement._AttackNames = _AttackNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHeldByAttackRequirement CopyRequirement = (OpponentHeldByAttackRequirement)Copy;
            _AttackNames = CopyRequirement._AttackNames;
        }

        #region Properties

        [Category("Hold")]
        [Description("The names of the attacks, separated by |.")]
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

        #endregion
    }
}
