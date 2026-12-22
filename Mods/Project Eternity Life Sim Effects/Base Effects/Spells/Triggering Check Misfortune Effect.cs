using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of the save or the spell attack, the target rolls twice and keeps the worse on its next roll of the kind of the check that triggered the
    // reaction, as its next Acrobatics check after one it critically failed (ActiveCondition.Misfortune). The condition ends once used, or at the end of the
    // last of the target's turns it lasts through. Added at the Spell Cast moment of a reaction to a check (Check Result).
    public sealed class TriggeringCheckMisfortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Triggering Check Misfortune";

        private string _ConditionName = "Misfortune";
        private string _When = "Failure";
        private int _Turns = 1;

        public TriggeringCheckMisfortuneEffect()
            : base(Name, false)
        {
        }

        public TriggeringCheckMisfortuneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _When = BR.ReadString();
            _Turns = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_When);
            BW.Write(_Turns);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Check != null;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            CheckEvent TriggeringCheck = SpellCastContext.Trigger.Check;
            string RollName = CheckEvent.GetRollName(TriggeringCheck.Kind, TriggeringCheck.SkillName);
            RollCondition MisfortuneCondition = new RollCondition();
            MisfortuneCondition.Name = _ConditionName + " (" + RollName + ")";
            MisfortuneCondition.When = _When;
            MisfortuneCondition.Misfortune = RollName;
            MisfortuneCondition.Clock = "";
            MisfortuneCondition.Rounds = _Turns;
            // The condition loses its rounds at the end of the target's turns: the turn under way ends one of them first.
            if (Params.BattleContext.Fight.Active == TriggeringCheck.Creature)
            {
                MisfortuneCondition.Rounds++;
            }

            MisfortuneCondition.OriginSpell = SpellCastContext.LastingSpell;
            SpellCastContext.ListCondition.Add(MisfortuneCondition);

            return "Misfortune on the triggering check";
        }

        // The AI twists the next roll of an enemy only.
        public override bool PreviewForAI()
        {
            return Params.BattleContext.Fight.Relations.IsEnemy(Params.BattleContext.Self, Params.SpellCastContext.Trigger.Check.Creature);
        }

        protected override BaseEffect DoCopy()
        {
            TriggeringCheckMisfortuneEffect NewEffect = new TriggeringCheckMisfortuneEffect(Params);

            NewEffect._ConditionName = _ConditionName;
            NewEffect._When = _When;
            NewEffect._Turns = _Turns;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TriggeringCheckMisfortuneEffect CopyEffect = (TriggeringCheckMisfortuneEffect)Copy;

            _ConditionName = CopyEffect._ConditionName;
            _When = CopyEffect._When;
            _Turns = CopyEffect._Turns;
        }

        #region Properties

        [Category("Condition")]
        [Description("The name of the condition; the roll it twists follows it, as Misfortune (Acrobatics).")]
        [DefaultValue("Misfortune")]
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

        [Category("Condition")]
        [Description("Save degree: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure. Spell attack: Hit or Critical.")]
        [DefaultValue("Failure")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Condition")]
        [Description("The target's turns the condition lasts through, ending at the end of the last: 1 for until the end of its next turn. The turn under way doesn't count.")]
        [DefaultValue(1)]
        public int Turns
        {
            get
            {
                return _Turns;
            }
            set
            {
                _Turns = value;
            }
        }

        #endregion
    }
}
