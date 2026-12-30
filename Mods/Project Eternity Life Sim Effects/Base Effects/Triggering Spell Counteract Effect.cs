using System;
using System.IO;
using ProjectEternity.Core;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A reaction spell attempts to counteract the spell being cast that triggered it, at the rank it is cast at with its user's counteract modifier, or does it
    // automatically. On a success, the spell is counteracted, turned back on its user when it targets the reactor, or goes on while the reactor gains a copy
    // to cast once until the end of its next turn, at the reaction's rank and without a slot (TriggeringSpellGrant). Added at the Casts A Spell moment.
    public sealed class TriggeringSpellCounteractEffect : LifeSimEffect
    {
        public enum Successes : byte { Counteracts, TurnsBackOnCaster, GrantsCopy }

        public const string Name = "Life Sim Triggering Spell Counteract";

        private Successes _OnSuccess = Successes.Counteracts;
        private bool _Automatic = false;
        private string _CapabilityFolder = "Pathfinder 2e/Spells";

        public TriggeringSpellCounteractEffect()
            : base(Name, false)
        {
        }

        public TriggeringSpellCounteractEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OnSuccess = (Successes)BR.ReadByte();
            _Automatic = BR.ReadBoolean();
            _CapabilityFolder = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_OnSuccess);
            BW.Write(_Automatic);
            BW.Write(_CapabilityFolder);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Spell != null && Trigger.Spell.CastSpell != null && !Trigger.Spell.Counteracted
                && (_OnSuccess != Successes.GrantsCopy || TriggeringSpellGrant.HasCapability(Trigger.Spell.CastSpell))
                && (_OnSuccess != Successes.TurnsBackOnCaster || Trigger.Spell.ListTarget.Contains(Params.BattleContext.Self));
        }

        protected override string DoExecuteEffect()
        {
            TriggeringSpell CounteredSpell = Params.SpellCastContext.Trigger.Spell;
            PlayerCharacter Reactor = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            Reactor.Animation.PlaySpellGesture(GestureNames.Counterspell, CounteredSpell.CastSpell, CounteredSpell.Look);
            CombatLogLine CounteractLine = new CombatLogLine().AddCombatant(Reactor).AddText(" counters ").AddAction(CounteredSpell.SpellName);
            bool Succeeds = true;
            if (_Automatic)
            {
                CounteractLine.AddText(" automatically");
            }
            else
            {
                int CheckModifier = Fight.Spells.GetCounteractModifier(Reactor, Params.SpellCastContext.SourceName);
                StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, CheckModifier, 0, CounteredSpell.DifficultyClass);
                Succeeds = CounteractRules.Counteracts(Degree, Params.SpellCastContext.CastRank, CounteredSpell.CastRank);
                CounteractLine.AddText(": ").AddDegree(Degree);
            }

            if (Succeeds)
            {
                ApplySuccess(CounteredSpell, Reactor, CounteractLine);
            }

            Fight.ReportOutcome(CounteractLine.AddText("."));

            return "Triggering spell counteract";
        }

        // The AI acts against the spells of its foes.
        public override bool PreviewForAI()
        {
            return Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Self, Params.SpellCastContext.Trigger.Spell.SpellUser);
        }

        private void ApplySuccess(TriggeringSpell CounteredSpell, PlayerCharacter Reactor, CombatLogLine CounteractLine)
        {
            switch (_OnSuccess)
            {
                case Successes.TurnsBackOnCaster:
                    CounteredSpell.TurnedBackFrom = Reactor;
                    CounteractLine.AddText(", it is turned back on ").AddCombatant(CounteredSpell.SpellUser);
                    break;

                case Successes.GrantsCopy:
                    TriggeringSpellGrant.Grant(Reactor, Params.SpellCastContext.LastingSpell, CounteredSpell.CastSpell, _CapabilityFolder, 0, false);
                    CounteractLine.AddText(", ").AddCombatant(Reactor).AddText(" can cast it until the end of its next turn");
                    break;

                default:
                    CounteredSpell.Counteracted = true;
                    CounteractLine.AddText(", it is counteracted");
                    break;
            }
        }

        protected override BaseEffect DoCopy()
        {
            TriggeringSpellCounteractEffect NewEffect = new TriggeringSpellCounteractEffect(Params);

            NewEffect._OnSuccess = _OnSuccess;
            NewEffect._Automatic = _Automatic;
            NewEffect._CapabilityFolder = _CapabilityFolder;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TriggeringSpellCounteractEffect CopyEffect = (TriggeringSpellCounteractEffect)Copy;

            _OnSuccess = CopyEffect._OnSuccess;
            _Automatic = CopyEffect._Automatic;
            _CapabilityFolder = CopyEffect._CapabilityFolder;
        }

        #region Properties

        [Category("Counteract")]
        [Description("What a success does: counteracts the spell, turns it back on its user, or gives the reactor a copy of it.")]
        [DefaultValue(Successes.Counteracts)]
        public Successes OnSuccess
        {
            get
            {
                return _OnSuccess;
            }
            set
            {
                _OnSuccess = value;
            }
        }

        [Category("Counteract")]
        [Description("True when the counteract succeeds without a check.")]
        [DefaultValue(false)]
        public bool Automatic
        {
            get
            {
                return _Automatic;
            }
            set
            {
                _Automatic = value;
            }
        }

        [Category("Counteract")]
        [Description("The folder of the capabilities that cast spells, for a copy: the copied spell's capability has its name there.")]
        [DefaultValue("Pathfinder 2e/Spells")]
        public string CapabilityFolder
        {
            get
            {
                return _CapabilityFolder;
            }
            set
            {
                _CapabilityFolder = value;
            }
        }

        #endregion
    }
}
