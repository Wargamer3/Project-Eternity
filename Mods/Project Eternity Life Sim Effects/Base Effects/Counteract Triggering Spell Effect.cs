using System;
using System.IO;
using ProjectEternity.Core;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A reaction spell counteracts the spell that triggered it, whose save or spell attack it reacts to: its user loses a spell slot it could cast a spell of
    // a countering trait from, the lowest slot of a rank at least the triggering spell's or else its highest, and attempts to counteract with that slot's rank.
    // A counteracted spell affects no creature still to resolve. Added at the moment the reaction acts on.
    public sealed class CounteractTriggeringSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Counteract Triggering Spell";

        private string _Counters = "Earth=Plant|Wood;Water=Earth;Fire=Water;Metal=Fire;Plant=Metal;Wood=Metal";

        public CounteractTriggeringSpellEffect()
            : base(Name, false)
        {
        }

        public CounteractTriggeringSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Counters = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Counters);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Spell != null && !Trigger.Spell.Counteracted && GetCounteringSpell(Trigger.Spell) != null;
        }

        protected override string DoExecuteEffect()
        {
            TriggeringSpell CounteredSpell = Params.SpellCastContext.Trigger.Spell;
            PlayerCharacter SpellUser = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            SpellUser.Animation.PlaySpellGesture(GestureNames.Counterspell, CounteredSpell.CastSpell, CounteredSpell.Look);
            CastableSpell CounteringSpell = GetCounteringSpell(CounteredSpell);
            int CounteractRank = CounteringSpell.GetCastRank(true);
            CounteringSpell.SpendCastResource(CounteractRank);
            int CheckModifier = Fight.Spells.GetCounteractModifier(SpellUser, CounteringSpell.GetSourceName());
            StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, CheckModifier, 0, CounteredSpell.DifficultyClass);
            CombatLogLine CounteractLine = new CombatLogLine().AddCombatant(SpellUser).AddText(" loses a rank ").AddNumber(CounteractRank).AddText(" slot of ")
                .AddAction(CounteringSpell.CastSpell.Name).AddText(" to counter ").AddAction(CounteredSpell.SpellName).AddText(": ").AddDegree(Degree);
            if (CounteractRules.Counteracts(Degree, CounteractRank, CounteredSpell.CastRank))
            {
                CounteredSpell.Counteracted = true;
                CounteractLine.AddText(", it is counteracted");
            }

            Fight.ReportOutcome(CounteractLine.AddText("."));

            return "Counteract triggering spell";
        }

        // The AI counteracts the spells of its foes.
        public override bool PreviewForAI()
        {
            return Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Self, Params.SpellCastContext.Trigger.Spell.SpellUser);
        }

        // The spell of a countering trait whose slot the reactor loses: the one it casts at the lowest rank at least the triggering spell's, or else at the highest.
        // Null when it has none to cast.
        private CastableSpell GetCounteringSpell(TriggeringSpell CounteredSpell)
        {
            List<string> ListCounteringTrait = GetCounteringTraits(CounteredSpell);
            PlayerCharacter SpellUser = Params.BattleContext.Self;
            CastableSpell ChosenSpell = null;
            int ChosenRank = 0;
            foreach (Spell OwnedSpell in SpellUser.GetKnownAndPreparedSpells())
            {
                if (OwnedSpell.SpellType != Spell.SpellTypes.Spell || !HasCounteringTrait(OwnedSpell, ListCounteringTrait))
                {
                    continue;
                }

                CastableSpell CounteringSpell = new CastableSpell(SpellUser, OwnedSpell);
                int Rank = CounteringSpell.GetCastRank(true);
                if (Rank > 0 && (ChosenSpell == null || IsBetterSlot(Rank, ChosenRank, CounteredSpell.CastRank)))
                {
                    ChosenSpell = CounteringSpell;
                    ChosenRank = Rank;
                }
            }

            return ChosenSpell;
        }

        private static bool IsBetterSlot(int Rank, int ChosenRank, int CounteredRank)
        {
            if (Rank >= CounteredRank)
            {
                return ChosenRank < CounteredRank || Rank < ChosenRank;
            }

            return ChosenRank < CounteredRank && Rank > ChosenRank;
        }

        // The traits whose spells counter the triggering spell, from each of its traits Counters lists.
        private List<string> GetCounteringTraits(TriggeringSpell CounteredSpell)
        {
            List<string> ListCounteringTrait = new List<string>();
            foreach (string CounterEntry in _Counters.Split(';'))
            {
                string[] ArrayCounterPart = CounterEntry.Split('=');
                if (ArrayCounterPart.Length == 2 && CounteredSpell.HasTrait(ArrayCounterPart[0].Trim()))
                {
                    foreach (string CounteringTrait in ArrayCounterPart[1].Split('|'))
                    {
                        ListCounteringTrait.Add(CounteringTrait.Trim());
                    }
                }
            }

            return ListCounteringTrait;
        }

        private static bool HasCounteringTrait(Spell OwnedSpell, List<string> ListCounteringTrait)
        {
            foreach (string CounteringTrait in ListCounteringTrait)
            {
                if (SaveEffect.HasTraitName(OwnedSpell.ListTraitsRelativePath, CounteringTrait))
                {
                    return true;
                }
            }

            return false;
        }

        protected override BaseEffect DoCopy()
        {
            CounteractTriggeringSpellEffect NewEffect = new CounteractTriggeringSpellEffect(Params);

            NewEffect._Counters = _Counters;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            CounteractTriggeringSpellEffect CopyEffect = (CounteractTriggeringSpellEffect)Copy;

            _Counters = CopyEffect._Counters;
        }

        #region Properties

        [Category("Counteract")]
        [Description("Each trait of the triggering spell and the traits of the spells that counter it, as Earth=Plant|Wood, separated by ;. Trait names, not paths.")]
        [DefaultValue("Earth=Plant|Wood;Water=Earth;Fire=Water;Metal=Fire;Plant=Metal;Wood=Metal")]
        public string Counters
        {
            get
            {
                return _Counters;
            }
            set
            {
                _Counters = value;
            }
        }

        #endregion
    }
}
