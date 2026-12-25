using System.IO;
using System.ComponentModel;
using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell is cast with several of its options at once, as two of the four powers of a mantle. Runs at the Spell Cast moment, after the effects that offer the options. The
    // Spell Cast Choice requirement is met for each option taken.
    public sealed class SpellCombinesCastChoicesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Combines Cast Choices";

        private int _OptionCount = 2;
        private bool _ChangesOnSustain = false;
        private string _OptionsTakenAlone = "";

        public SpellCombinesCastChoicesEffect()
            : base(Name, false)
        {
        }

        public SpellCombinesCastChoicesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OptionCount = BR.ReadInt32();
            _ChangesOnSustain = BR.ReadBoolean();
            _OptionsTakenAlone = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OptionCount);
            BW.Write(_ChangesOnSustain);
            BW.Write(_OptionsTakenAlone);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            List<string> ListCastChoice = SpellCastContext.ListCastChoice;
            List<string> ListOptionTakenAlone = new List<string>();
            foreach (string OptionTakenAlone in _OptionsTakenAlone.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (ListCastChoice.Remove(OptionTakenAlone))
                {
                    ListOptionTakenAlone.Add(OptionTakenAlone);
                }
            }

            List<string> ListCombination = SpellOptions.GetCombinations(ListCastChoice, Math.Min(_OptionCount, ListCastChoice.Count));
            ListCastChoice.Clear();
            ListCastChoice.AddRange(ListOptionTakenAlone);
            ListCastChoice.AddRange(ListCombination);
            if (_ChangesOnSustain)
            {
                SpellSustainRules SustainRules = SpellCastContext.LastingSpell.SustainRules;
                SustainRules.ChangesOption = true;
                foreach (string Combination in ListCombination)
                {
                    if (SpellOptions.DiffersByOne(SpellCastContext.Choice, Combination))
                    {
                        SustainRules.ListChoice.Add(Combination);
                    }
                }
            }

            return _OptionCount + " options";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCombinesCastChoicesEffect NewEffect = new SpellCombinesCastChoicesEffect(Params);
            NewEffect._OptionCount = _OptionCount;
            NewEffect._ChangesOnSustain = _ChangesOnSustain;
            NewEffect._OptionsTakenAlone = _OptionsTakenAlone;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCombinesCastChoicesEffect CopyEffect = (SpellCombinesCastChoicesEffect)Copy;
            _OptionCount = CopyEffect._OptionCount;
            _ChangesOnSustain = CopyEffect._ChangesOnSustain;
            _OptionsTakenAlone = CopyEffect._OptionsTakenAlone;
        }

        #region Properties

        [Category("Choices")]
        [Description("How many options the cast takes. All of them when fewer are offered.")]
        [DefaultValue(2)]
        public int OptionCount
        {
            get
            {
                return _OptionCount;
            }
            set
            {
                _OptionCount = value;
            }
        }

        [Category("Choices")]
        [Description("True when the spell user can Sustain the spell to change one of the options taken for another.")]
        [DefaultValue(false)]
        public bool ChangesOnSustain
        {
            get
            {
                return _ChangesOnSustain;
            }
            set
            {
                _ChangesOnSustain = value;
            }
        }

        [Category("Spell")]
        [Description("Options of the spell that are never combined, separated by commas. They come before the combinations of the others.")]
        [DefaultValue("")]
        public string OptionsTakenAlone
        {
            get
            {
                return _OptionsTakenAlone;
            }
            set
            {
                _OptionsTakenAlone = value;
            }
        }

        #endregion
    }
}
