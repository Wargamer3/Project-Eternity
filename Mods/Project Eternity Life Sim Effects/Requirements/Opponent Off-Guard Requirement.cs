using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is off-guard to the character, for an attack that needs an opening.
    public sealed class OpponentOffGuardRequirement : LifeSimRequirement
    {
        private bool _ToRangedAttack = false;

        public OpponentOffGuardRequirement()
            : this(null)
        {
        }

        public OpponentOffGuardRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Off-Guard", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ToRangedAttack = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ToRangedAttack);
        }

        public override bool CanActivatePassive()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            if (BattleContext.Opponent == null || BattleContext.Self.Combat.CombatEncounter == null)
            {
                return false;
            }

            CharacterCombat OpponentCombat = BattleContext.Opponent.Combat;
            return BattleContext.Self.Combat.CombatEncounter.Fight.TargetOffGuard(BattleContext.Self, BattleContext.Opponent, _ToRangedAttack)
                || (!_ToRangedAttack && OpponentCombat.HasStrikeOpening(BattleContext.Self, BattleContext.Self.Combat.CurrentWeapon()));
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentOffGuardRequirement NewRequirement = new OpponentOffGuardRequirement(Params);
            NewRequirement._ToRangedAttack = _ToRangedAttack;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentOffGuardRequirement CopyRequirement = (OpponentOffGuardRequirement)Copy;
            _ToRangedAttack = CopyRequirement._ToRangedAttack;
        }

        #region Properties

        [Category("Opponent")]
        [Description("To a ranged attack, which gains nothing from an opening left to melee attacks.")]
        [DefaultValue(false)]
        public bool ToRangedAttack
        {
            get
            {
                return _ToRangedAttack;
            }
            set
            {
                _ToRangedAttack = value;
            }
        }

        #endregion
    }
}
