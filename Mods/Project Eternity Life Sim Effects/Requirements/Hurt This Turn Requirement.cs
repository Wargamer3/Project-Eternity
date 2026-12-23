using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a creature was already damaged in the turn in progress: an enemy or the opponent by the user of the skill, or any other creature by the opponent.
    public sealed class HurtThisTurnRequirement : LifeSimRequirement
    {
        public enum HurtCreatures : byte { AnyEnemy, Opponent, ByOpponent }

        private HurtCreatures _HurtCreature = HurtCreatures.AnyEnemy;
        private bool _Excluded = false;

        public HurtThisTurnRequirement()
            : this(null)
        {
        }

        public HurtThisTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Hurt This Turn", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HurtCreature = (HurtCreatures)BR.ReadByte();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_HurtCreature);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (_HurtCreature == HurtCreatures.AnyEnemy)
            {
                return HasHurtEnemy(Self) != _Excluded;
            }

            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Opponent == null)
            {
                return false;
            }

            if (_HurtCreature == HurtCreatures.Opponent)
            {
                return Self.Combat.ListHurtThisTurn.Contains(Opponent) != _Excluded;
            }

            return (Opponent.Combat.ListHurtThisTurn.Count > 0) != _Excluded;
        }

        private bool HasHurtEnemy(PlayerCharacter Self)
        {
            foreach (PlayerCharacter DamagedCreature in Self.Combat.ListHurtThisTurn)
            {
                if (Params.BattleContext.Fight.Relations.IsEnemy(Self, DamagedCreature))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            HurtThisTurnRequirement NewRequirement = new HurtThisTurnRequirement(Params);
            NewRequirement._HurtCreature = _HurtCreature;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            HurtThisTurnRequirement CopyRequirement = (HurtThisTurnRequirement)Copy;
            _HurtCreature = CopyRequirement._HurtCreature;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Damage")]
        [Description("AnyEnemy: the user of the skill damaged one of its enemies. Opponent: it damaged the opponent. ByOpponent: the opponent damaged another creature.")]
        [DefaultValue(HurtCreatures.AnyEnemy)]
        public HurtCreatures HurtCreature
        {
            get
            {
                return _HurtCreature;
            }
            set
            {
                _HurtCreature = value;
            }
        }

        [Category("Damage")]
        [Description("True for a turn without that damage.")]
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
