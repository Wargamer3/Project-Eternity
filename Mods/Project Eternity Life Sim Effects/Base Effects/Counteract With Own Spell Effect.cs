using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A reaction attempts to counteract the spell being cast with one its user knows: it loses that spell as if it had cast it, or spends a Focus Point instead, and counteracts at
    // the rank it lost. A counteracted spell does nothing, or takes effect on its user alone when it is turned back. Added at the Casts A Spell moment.
    public sealed class CounteractWithOwnSpellEffect : LifeSimEffect
    {
        public enum OwnSpells : byte { SameSpell, SpellSharingTrait, FocusPoint }

        public const string Name = "Life Sim Counteract With Own Spell";

        private OwnSpells _OwnSpell = OwnSpells.SameSpell;
        private string _IgnoredTraits = "Concentrate|Manipulate|Arcane|Divine|Occult|Primal";
        private bool _TurnsBack = false;

        public CounteractWithOwnSpellEffect()
            : base(Name, false)
        {
        }

        public CounteractWithOwnSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OwnSpell = (OwnSpells)BR.ReadByte();
            _IgnoredTraits = BR.ReadString();
            _TurnsBack = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_OwnSpell);
            BW.Write(_IgnoredTraits);
            BW.Write(_TurnsBack);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            if (Trigger == null || Trigger.Spell == null || Trigger.Spell.CastSpell == null || Trigger.Spell.Counteracted)
            {
                return false;
            }

            if (_OwnSpell == OwnSpells.FocusPoint)
            {
                return Params.BattleContext.Self.Combat.Focus.Points > 0;
            }

            return GetCounteringSpell(Trigger.Spell) != null;
        }

        protected override string DoExecuteEffect()
        {
            TriggeringSpell CounteredSpell = Params.SpellCastContext.Trigger.Spell;
            PlayerCharacter Reactor = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            Reactor.Animation.PlaySpellGesture(GestureNames.Counterspell, CounteredSpell.CastSpell, CounteredSpell.Look);
            CombatLogLine CounteractLine = new CombatLogLine().AddCombatant(Reactor);
            int CounteractRank = PracticeMath.CantripRank(Reactor.Level);
            string SourceName = Reactor.Combat.SlotSpellcastingSourceName;
            if (_OwnSpell == OwnSpells.FocusPoint)
            {
                Reactor.Combat.Focus.SpendPoint();
                CounteractLine.AddText(" spends a Focus Point");
            }
            else
            {
                CastableSpell CounteringSpell = GetCounteringSpell(CounteredSpell);
                CounteractRank = CounteringSpell.GetCastRank();
                SourceName = CounteringSpell.GetSourceName();
                CounteringSpell.SpendCastResource(CounteractRank);
                CounteractLine.AddText(" uses ").AddAction(CounteringSpell.CastSpell.Name);
            }

            int CheckModifier = Fight.Spells.GetCounteractModifier(Reactor, SourceName);
            StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, CheckModifier, 0, CounteredSpell.DifficultyClass);
            CounteractLine.AddText(" to counter ").AddAction(CounteredSpell.SpellName).AddText(" at rank ").AddNumber(CounteractRank).AddText(": ").AddDegree(Degree);
            if (CounteractRules.Counteracts(Degree, CounteractRank, CounteredSpell.CastRank))
            {
                CounteractSpell(CounteredSpell, CounteractLine);
            }

            Fight.ReportOutcome(CounteractLine.AddText("."));

            return "Counteract with a spell";
        }

        private void CounteractSpell(TriggeringSpell CounteredSpell, CombatLogLine CounteractLine)
        {
            if (_TurnsBack && CounteredSpell.ListTarget.Count > 0)
            {
                CounteredSpell.IsTurnedOnUser = true;
                CounteractLine.AddText(", it is turned back on ").AddCombatant(CounteredSpell.SpellUser);
                return;
            }

            CounteredSpell.Counteracted = true;
            CounteractLine.AddText(", it is counteracted");
        }

        // The AI counteracts the spells of its foes.
        public override bool PreviewForAI()
        {
            return Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Self, Params.SpellCastContext.Trigger.Spell.SpellUser);
        }

        // The spell the reactor loses: the lowest rank that is at least the rank of the triggering spell, or else its highest. Null when it has none that fits.
        private CastableSpell GetCounteringSpell(TriggeringSpell CounteredSpell)
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            List<Spell> ListOwnedSpell = new List<Spell>(Reactor.GetKnownAndPreparedSpells());
            if (_OwnSpell == OwnSpells.SpellSharingTrait && !KnowsSpell(ListOwnedSpell, CounteredSpell.CastSpell))
            {
                return null;
            }

            CastableSpell ChosenSpell = null;
            int ChosenRank = 0;
            foreach (Spell OwnedSpell in ListOwnedSpell)
            {
                if (!CountersWith(OwnedSpell, CounteredSpell))
                {
                    continue;
                }

                CastableSpell CounteringSpell = new CastableSpell(Reactor, OwnedSpell);
                int Rank = CounteringSpell.GetCastRank();
                if (Rank > 0 && (ChosenSpell == null || IsBetterRank(Rank, ChosenRank, CounteredSpell.CastRank)))
                {
                    ChosenSpell = CounteringSpell;
                    ChosenRank = Rank;
                }
            }

            return ChosenSpell;
        }

        private static bool KnowsSpell(List<Spell> ListOwnedSpell, Spell CastSpell)
        {
            foreach (Spell OwnedSpell in ListOwnedSpell)
            {
                if (OwnedSpell.RelativePath == CastSpell.RelativePath)
                {
                    return true;
                }
            }

            return false;
        }

        private bool CountersWith(Spell OwnedSpell, TriggeringSpell CounteredSpell)
        {
            if (_OwnSpell == OwnSpells.SameSpell)
            {
                return OwnedSpell.RelativePath == CounteredSpell.CastSpell.RelativePath;
            }

            return OwnedSpell.SpellType == Spell.SpellTypes.Spell && SharesTrait(OwnedSpell, CounteredSpell.CastSpell);
        }

        private bool SharesTrait(Spell OwnedSpell, Spell CastSpell)
        {
            string[] ArrayIgnoredTrait = _IgnoredTraits.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            foreach (string TraitPath in CastSpell.ListTraitsRelativePath)
            {
                if (OwnedSpell.HasTrait(TraitPath) && !IsIgnored(TraitPath, ArrayIgnoredTrait))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsIgnored(string TraitPath, string[] ArrayIgnoredTrait)
        {
            List<string> ListTraitPath = new List<string>();
            ListTraitPath.Add(TraitPath);
            foreach (string IgnoredTrait in ArrayIgnoredTrait)
            {
                if (SaveEffect.HasTraitName(ListTraitPath, IgnoredTrait))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsBetterRank(int Rank, int ChosenRank, int CounteredRank)
        {
            if (Rank >= CounteredRank)
            {
                return ChosenRank < CounteredRank || Rank < ChosenRank;
            }

            return ChosenRank < CounteredRank && Rank > ChosenRank;
        }

        protected override BaseEffect DoCopy()
        {
            CounteractWithOwnSpellEffect NewEffect = new CounteractWithOwnSpellEffect(Params);
            NewEffect._OwnSpell = _OwnSpell;
            NewEffect._IgnoredTraits = _IgnoredTraits;
            NewEffect._TurnsBack = _TurnsBack;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            CounteractWithOwnSpellEffect CopyEffect = (CounteractWithOwnSpellEffect)Copy;
            _OwnSpell = CopyEffect._OwnSpell;
            _IgnoredTraits = CopyEffect._IgnoredTraits;
            _TurnsBack = CopyEffect._TurnsBack;
        }

        #region Properties

        [Category("Counteract")]
        [Description("What the reactor spends: the spell being cast, a spell that shares a trait with it when the reactor also knows it, or a Focus Point.")]
        [DefaultValue(OwnSpells.SameSpell)]
        public OwnSpells OwnSpell
        {
            get
            {
                return _OwnSpell;
            }

            set
            {
                _OwnSpell = value;
            }
        }

        [Category("Counteract")]
        [Description("The names of the traits that don't count as shared, separated by |.")]
        [DefaultValue("Concentrate|Manipulate|Arcane|Divine|Occult|Primal")]
        public string IgnoredTraits
        {
            get
            {
                return _IgnoredTraits;
            }

            set
            {
                _IgnoredTraits = value;
            }
        }

        [Category("Counteract")]
        [Description("A counteracted spell with targets takes effect on its user instead of being lost.")]
        [DefaultValue(false)]
        public bool TurnsBack
        {
            get
            {
                return _TurnsBack;
            }

            set
            {
                _TurnsBack = value;
            }
        }

        #endregion
    }
}
