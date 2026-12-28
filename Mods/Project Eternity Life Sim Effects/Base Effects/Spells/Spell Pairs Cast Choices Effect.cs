using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell is cast with one of its options and one of a second list, as a skill and a saving throw. Runs at the Spell Cast moment, after the effects that offer the
    // options. The Spell Cast Choice requirement is met for both.
    public sealed class SpellPairsCastChoicesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Pairs Cast Choices";

        private string _SecondChoices = "";
        private bool _ChangesOnSustain = false;

        public SpellPairsCastChoicesEffect()
            : base(Name, false)
        {
        }

        public SpellPairsCastChoicesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SecondChoices = BR.ReadString();
            _ChangesOnSustain = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SecondChoices);
            BW.Write(_ChangesOnSustain);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            List<string> ListPair = SpellOptions.GetPairs(SpellCastContext.ListCastChoice, _SecondChoices.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            SpellCastContext.ListCastChoice.Clear();
            SpellCastContext.ListCastChoice.AddRange(ListPair);
            if (_ChangesOnSustain)
            {
                SpellSustainRules SustainRules = SpellCastContext.LastingSpell.SustainRules;
                SustainRules.ChangesOption = true;
                foreach (string Pair in ListPair)
                {
                    if (SpellOptions.DiffersByOne(SpellCastContext.Choice, Pair))
                    {
                        SustainRules.ListChoice.Add(Pair);
                    }
                }
            }

            return "Two options";
        }

        protected override BaseEffect DoCopy()
        {
            SpellPairsCastChoicesEffect NewEffect = new SpellPairsCastChoicesEffect(Params);
            NewEffect._SecondChoices = _SecondChoices;
            NewEffect._ChangesOnSustain = _ChangesOnSustain;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellPairsCastChoicesEffect CopyEffect = (SpellPairsCastChoicesEffect)Copy;
            _SecondChoices = CopyEffect._SecondChoices;
            _ChangesOnSustain = CopyEffect._ChangesOnSustain;
        }

        #region Properties

        [Category("Effects")]
        [Description("The options of the second list, separated by commas.")]
        [DefaultValue("")]
        public string SecondChoices
        {
            get
            {
                return _SecondChoices;
            }

            set
            {
                _SecondChoices = value;
            }
        }

        [Category("Effects")]
        [Description("True when the spell user can Sustain the spell to change one of the two options for another.")]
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

        #endregion
    }
}
