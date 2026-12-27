using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent has a circumstance bonus to the initiative roll that comes, as one warned of danger. Runs at the Before Initiative moment.
    public sealed class InitiativeBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Initiative Bonus";

        private int _Bonus = 1;

        public InitiativeBonusEffect()
            : base(Name, false)
        {
        }

        public InitiativeBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter WarnedCombatant = Params.BattleContext.Opponent;
            WarnedCombatant.Combat.InitiativeCircumstanceBonus = Math.Max(WarnedCombatant.Combat.InitiativeCircumstanceBonus, _Bonus);
            if (WarnedCombatant == Params.BattleContext.Self)
            {
                Params.BattleContext.Fight.Report(new CombatLogLine().AddCombatant(WarnedCombatant).AddText(" senses danger."));
                return "Senses danger";
            }

            Params.BattleContext.Fight.Report(new CombatLogLine().AddCombatant(Params.BattleContext.Self).AddText(" warns ").AddCombatant(WarnedCombatant).AddText(" of danger."));
            return "Warned";
        }

        protected override BaseEffect DoCopy()
        {
            InitiativeBonusEffect NewEffect = new InitiativeBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            InitiativeBonusEffect CopyEffect = (InitiativeBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Initiative")]
        [Description("The circumstance bonus. The highest one counts.")]
        [DefaultValue(1)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }
            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
