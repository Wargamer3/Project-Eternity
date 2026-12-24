using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon of the Strike stays in the body of its target, which it shows to the others: they need no flat check to target it when it is concealed, and an easier one
    // when it is hidden. Interact actions of the target or of a creature beside it pull the weapon out. Runs once the Strike hit.
    public sealed class StrikeLodgesWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Lodges Weapon";

        private string _ConditionName = "Lodged Weapon";
        private int _Interactions = 2;

        public StrikeLodgesWeaponEffect()
            : base(Name, false)
        {
        }

        public StrikeLodgesWeaponEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Interactions = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Interactions);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Opponent.CurrentHP > 0 && WeaponGrip.CanLose(Params.BattleContext.Self, Params.BattleContext.Roll.Weapon);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            RollCondition LodgedCondition = new RollCondition();
            LodgedCondition.Name = _ConditionName;
            LodgedCondition.Flag = EncounterSight.PinpointedFlag + "," + ConditionRules.NeverUndetectedFlag;
            LodgedCondition.InteractionsToEnd = _Interactions;
            ActiveCondition BearerCondition = Target.Combat.AddIndependentCondition(LodgedCondition, Self);
            Self.Combat.CombatEncounter.LodgedWeapons.Lodge(Self, Params.BattleContext.Roll.Weapon, Target, BearerCondition);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddAction(Params.BattleContext.Roll.Weapon.Name).AddText(" stays in ").AddCombatant(Target).AddText("."));

            return _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeLodgesWeaponEffect NewEffect = new StrikeLodgesWeaponEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Interactions = _Interactions;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeLodgesWeaponEffect CopyEffect = (StrikeLodgesWeaponEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Interactions = CopyEffect._Interactions;
        }

        #region Properties

        [Category("Weapon")]
        [Description("The name of the condition the target has while the weapon is in its body.")]
        [DefaultValue("Lodged Weapon")]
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
        [Description("How many Interact actions pull the weapon out.")]
        [DefaultValue(2)]
        public int Interactions
        {
            get
            {
                return _Interactions;
            }
            set
            {
                _Interactions = value;
            }
        }

        #endregion
    }
}
