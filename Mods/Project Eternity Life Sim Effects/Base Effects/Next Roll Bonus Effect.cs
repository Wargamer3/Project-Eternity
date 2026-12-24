using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a bonus for the first of the listed rolls against its opponent, as its next attack roll, and so can each of its allies (NextRollModifier).
    public sealed class NextRollBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Next Roll Bonus";

        private string _Kind = "Circumstance";
        private int _Value = 1;
        private string _Rolls = "Attack";
        private bool _IncludesAllies = false;

        public NextRollBonusEffect()
            : base(Name, false)
        {
        }

        public NextRollBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kind = BR.ReadString();
            _Value = BR.ReadInt32();
            _Rolls = BR.ReadString();
            _IncludesAllies = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Kind);
            BW.Write(_Value);
            BW.Write(_Rolls);
            BW.Write(_IncludesAllies);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter BonusGiver = BattleContext.Self;
            NextRollModifier GivenModifier = new NextRollModifier(new ActiveSpellModifier(_Kind, _Value, _Rolls), BattleContext.Opponent);
            BonusGiver.ActiveSpells.AddNextRollModifier(GivenModifier);
            CombatLogLine BonusLine = new CombatLogLine().AddCombatant(BonusGiver);
            if (_IncludesAllies)
            {
                foreach (PlayerCharacter Ally in GetAllies())
                {
                    Ally.ActiveSpells.AddNextRollModifier(GivenModifier);
                    BonusLine.AddText(", ").AddCombatant(Ally);
                }
            }

            BonusLine.AddText(": +" + _Value + " " + _Kind.ToLowerInvariant() + " bonus for the next roll against ").AddCombatant(BattleContext.Opponent);
            BattleContext.Fight.ReportLearned(BonusGiver, BonusLine.AddText(" (" + string.Join(", ", _Rolls.Split(',')) + ")."));
            return "+" + _Value + " " + _Rolls;
        }

        private List<PlayerCharacter> GetAllies()
        {
            Skirmish Fight = Params.BattleContext.Fight;
            PlayerCharacter BonusGiver = Params.BattleContext.Self;
            List<PlayerCharacter> ListAlly = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != BonusGiver && Combatant.CurrentHP > 0 && Fight.Relations.IsAllied(BonusGiver, Combatant))
                {
                    ListAlly.Add(Combatant);
                }
            }

            return ListAlly;
        }

        protected override BaseEffect DoCopy()
        {
            NextRollBonusEffect NewEffect = new NextRollBonusEffect(Params);
            NewEffect._Kind = _Kind;
            NewEffect._Value = _Value;
            NewEffect._Rolls = _Rolls;
            NewEffect._IncludesAllies = _IncludesAllies;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            NextRollBonusEffect CopyEffect = (NextRollBonusEffect)Copy;
            _Kind = CopyEffect._Kind;
            _Value = CopyEffect._Value;
            _Rolls = CopyEffect._Rolls;
            _IncludesAllies = CopyEffect._IncludesAllies;
        }

        #region Properties

        [Category("Bonus")]
        [Description("Type of the bonus: Circumstance or Status. Bonuses of the same type don't stack.")]
        [DefaultValue("Circumstance")]
        public string Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Bonus")]
        [Description("The bonus.")]
        [DefaultValue(1)]
        public int Value
        {
            get
            {
                return _Value;
            }
            set
            {
                _Value = value;
            }
        }

        [Category("Bonus")]
        [Description("The rolls it counts for, separated by commas: Attack, AC for an attack of the opponent, Fortitude, Reflex, Will. The first of them uses it.")]
        [DefaultValue("Attack")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }
            set
            {
                _Rolls = value;
            }
        }

        [Category("Bonus")]
        [Description("Each ally of the character in the fight has the bonus too, for a roll of its own.")]
        [DefaultValue(false)]
        public bool IncludesAllies
        {
            get
            {
                return _IncludesAllies;
            }
            set
            {
                _IncludesAllies = value;
            }
        }

        #endregion
    }
}
