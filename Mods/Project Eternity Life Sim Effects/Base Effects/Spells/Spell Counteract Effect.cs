using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell attempts to counteract an effect on its target: a spell effect, or the effect imposing one of the conditions, either one limited to the traits.
    // Several of these effects add to the same attempt, such as a heightened rank that adds conditions. Added at the Spell Cast moment.
    public sealed class SpellCounteractEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counteract";

        private bool _CounteractsSpells = false;
        private bool _CounteractsEveryEffect = false;
        private string _ConditionNames = "";
        private string _TraitPaths = "";
        private int _RankOffset = 0;

        public SpellCounteractEffect()
            : base(Name, false)
        {
        }

        public SpellCounteractEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CounteractsSpells = BR.ReadBoolean();
            _CounteractsEveryEffect = BR.ReadBoolean();
            _ConditionNames = BR.ReadString();
            _TraitPaths = BR.ReadString();
            _RankOffset = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CounteractsSpells);
            BW.Write(_CounteractsEveryEffect);
            BW.Write(_ConditionNames);
            BW.Write(_TraitPaths);
            BW.Write(_RankOffset);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellCounteract Counteract = Params.SpellCastContext.Counteract;
            if (_CounteractsSpells)
            {
                Counteract.CounteractsSpells = true;
            }

            if (_CounteractsEveryEffect)
            {
                Counteract.CounteractsEveryEffect = true;
            }

            foreach (string ConditionName in _ConditionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Counteract.ListConditionName.Contains(ConditionName))
                {
                    Counteract.ListConditionName.Add(ConditionName);
                }
            }

            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Counteract.ListTraitPath.Contains(TraitPath))
                {
                    Counteract.ListTraitPath.Add(TraitPath);
                }
            }

            Counteract.RankOffset += _RankOffset;
            return "Counteract";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCounteractEffect NewEffect = new SpellCounteractEffect(Params);
            NewEffect._CounteractsSpells = _CounteractsSpells;
            NewEffect._CounteractsEveryEffect = _CounteractsEveryEffect;
            NewEffect._ConditionNames = _ConditionNames;
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._RankOffset = _RankOffset;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCounteractEffect CopyEffect = (SpellCounteractEffect)Copy;
            _CounteractsSpells = CopyEffect._CounteractsSpells;
            _CounteractsEveryEffect = CopyEffect._CounteractsEveryEffect;
            _ConditionNames = CopyEffect._ConditionNames;
            _TraitPaths = CopyEffect._TraitPaths;
            _RankOffset = CopyEffect._RankOffset;
        }

        #region Properties

        [Category("Counteract")]
        [Description("Attempts to counteract a spell effect on the target: on a foe, one its side cast; on an ally, one its foes cast, including a spell whose conditions remain.")]
        [DefaultValue(false)]
        public bool CounteractsSpells
        {
            get
            {
                return _CounteractsSpells;
            }
            set
            {
                _CounteractsSpells = value;
            }
        }

        [Category("Counteract")]
        [Description("Ends every effect the check counteracts, instead of the strongest one.")]
        [DefaultValue(false)]
        public bool CounteractsEveryEffect
        {
            get
            {
                return _CounteractsEveryEffect;
            }
            set
            {
                _CounteractsEveryEffect = value;
            }
        }

        [Category("Counteract")]
        [Description("Conditions whose effect the spell attempts to counteract on the target, such as Frightened|Stupefied. The effect is the spell that imposed the condition, "
            + "or else the creature that imposed it. A natural state is not counteracted.")]
        [DefaultValue("")]
        public string ConditionNames
        {
            get
            {
                return _ConditionNames;
            }
            set
            {
                _ConditionNames = value;
            }
        }

        [Category("Counteract")]
        [Description("Traits the counteracted effect must have one of, such as the Emotion trait, separated by |. Empty for any effect. An effect that is not a spell has no traits.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Counteract")]
        [Description("Added to the rank of the spell for its counteract rank, such as -1 for a spell that counteracts as a spell 1 rank lower.")]
        [DefaultValue(0)]
        public int RankOffset
        {
            get
            {
                return _RankOffset;
            }
            set
            {
                _RankOffset = value;
            }
        }

        #endregion
    }
}
