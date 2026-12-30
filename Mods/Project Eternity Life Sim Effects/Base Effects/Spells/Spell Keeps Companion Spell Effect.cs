using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user casts another of its spells with this one, which keeps it until its trigger comes: one it can cast on itself alone, whose slot it spends too. The
    // options of the cast are the triggers, and the spells for each (Life Sim Spell Choice Part, Life Sim Spell Casts Companion Spell). Added at the Spell Cast moment.
    public sealed class SpellKeepsCompanionSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Companion Spell";

        private string _Triggers = "";
        private int _RankDifference = 3;

        public SpellKeepsCompanionSpellEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsCompanionSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Triggers = BR.ReadString();
            _RankDifference = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Triggers);
            BW.Write(_RankDifference);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.Choice.Length > 0)
            {
                SpellCastContext.Outcome.Companion = new CompanionSpell(SpellCastContext.Choice);
                return "Keeps a spell";
            }

            List<string> ListSpellText = CompanionSpell.GetSpellTexts(SpellCastContext.LastingSpell.SpellUser, SpellCastContext.CastRank - _RankDifference);
            foreach (string TriggerText in _Triggers.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                foreach (string SpellText in ListSpellText)
                {
                    SpellCastContext.ListCastChoice.Add(CastChoiceText.Join(TriggerText, SpellText));
                }
            }

            return "Offers the spells it can keep";
        }

        protected override BaseEffect DoCopy()
        {
            SpellKeepsCompanionSpellEffect NewEffect = new SpellKeepsCompanionSpellEffect(Params);
            NewEffect._Triggers = _Triggers;
            NewEffect._RankDifference = _RankDifference;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellKeepsCompanionSpellEffect CopyEffect = (SpellKeepsCompanionSpellEffect)Copy;
            _Triggers = CopyEffect._Triggers;
            _RankDifference = CopyEffect._RankDifference;
        }

        #region Properties

        [Category("Companion Spell")]
        [Description("What the spell user chooses from for the trigger, separated by |, as: When you are hurt|When a foe comes near.")]
        [DefaultValue("")]
        public string Triggers
        {
            get
            {
                return _Triggers;
            }

            set
            {
                _Triggers = value;
            }
        }

        [Category("Companion Spell")]
        [Description("How many ranks lower than the spell the companion spell is at most.")]
        [DefaultValue(3)]
        public int RankDifference
        {
            get
            {
                return _RankDifference;
            }

            set
            {
                _RankDifference = value;
            }
        }

        #endregion
    }
}
