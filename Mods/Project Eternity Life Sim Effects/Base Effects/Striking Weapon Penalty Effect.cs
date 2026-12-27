using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon or the part of the body that just hit the character in melee is hampered: its bearer has a circumstance penalty to its attacks with it, as with a blade covered with sap.
    public sealed class StrikingWeaponPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Striking Weapon Penalty";

        private string _ConditionName = "Covered in Sap";
        private int _Penalty = 1;
        private string _Clock = "End";
        private int _Rounds = 1;

        public StrikingWeaponPenaltyEffect()
            : base(Name, false)
        {
        }

        public StrikingWeaponPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Penalty = BR.ReadInt32();
            _Clock = BR.ReadString();
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Penalty);
            BW.Write(_Clock);
            BW.Write(_Rounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            // Gaining a condition can start other reactions, which write their own context.
            PlayerCharacter Attacker = Params.BattleContext.Opponent;
            Skirmish Fight = Params.BattleContext.Fight;
            string WeaponName = Params.BattleContext.Roll.Weapon.Name;
            RollCondition GivenCondition = new RollCondition();
            GivenCondition.Name = _ConditionName;
            GivenCondition.Value = _Penalty;
            GivenCondition.Circumstance = "Same Attack";
            GivenCondition.CircumstanceValue = _Penalty;
            GivenCondition.Clock = _Clock;
            GivenCondition.Rounds = _Rounds;
            GivenCondition.AttackSource = ReactionTrigger.GetAttackSource(WeaponName, false);
            BattleCondition.Ensure(GivenCondition);
            Attacker.Combat.TakeCondition(GivenCondition, Params.BattleContext.Self);
            CombatLogLine WeaponLine = new CombatLogLine().AddText("The ").AddAction(WeaponName).AddText(" of ").AddCombatant(Attacker);
            Fight.ReportOutcome(WeaponLine.AddText(" is ").AddCondition(_ConditionName.ToLowerInvariant()).AddText("."));
            return _ConditionName + ": -" + _Penalty + " to its attacks";
        }

        protected override BaseEffect DoCopy()
        {
            StrikingWeaponPenaltyEffect NewEffect = new StrikingWeaponPenaltyEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Penalty = _Penalty;
            NewEffect._Clock = _Clock;
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikingWeaponPenaltyEffect CopyEffect = (StrikingWeaponPenaltyEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Penalty = CopyEffect._Penalty;
            _Clock = CopyEffect._Clock;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Weapon")]
        [Description("The name of what hampers it, shown among the conditions of its bearer.")]
        [DefaultValue("Covered in Sap")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        [Category("Weapon")]
        [Description("The penalty.")]
        [DefaultValue(1)]
        public int Penalty
        {
            get
            {
                return _Penalty;
            }

            set
            {
                _Penalty = value;
            }
        }

        [Category("Weapon")]
        [Description("What its duration counts, as the clock of a spell's condition: End for the ends of the bearer's turns.")]
        [DefaultValue("End")]
        public string Clock
        {
            get
            {
                return _Clock;
            }

            set
            {
                _Clock = value;
            }
        }

        [Category("Weapon")]
        [Description("How many of them it lasts.")]
        [DefaultValue(1)]
        public int Rounds
        {
            get
            {
                return _Rounds;
            }

            set
            {
                _Rounds = value;
            }
        }

        #endregion
    }
}
