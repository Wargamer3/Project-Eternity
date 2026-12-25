using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell offers options of another one, as the shapes of a battle form, and does what that one does, at its own rank and for as long as that one lasts, once its user
    // takes one. An option the other spell doesn't name, as the only shape of a spell without options, does what the spell does. It offers nothing below the rank of the other
    // spell. Added at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellBorrowsOptionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Borrows Options";

        private string _SpellPath = "";
        private string _Choices = "";
        private Spell LoadedSpell;

        public SpellBorrowsOptionsEffect()
            : base(Name, false)
        {
        }

        public SpellBorrowsOptionsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _Choices = BR.ReadString();
            LoadedSpell = new Spell(_SpellPath);
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_Choices);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.CastRank < LoadedSpell.Rank)
            {
                return "Rank too low";
            }

            bool IsTaken = false;
            foreach (string BorrowedChoice in _Choices.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (!SpellCastContext.ListCastChoice.Contains(BorrowedChoice))
                {
                    SpellCastContext.ListCastChoice.Add(BorrowedChoice);
                }

                IsTaken |= BorrowedChoice == SpellCastContext.Choice;
            }

            if (IsTaken)
            {
                TakeEffects(SpellCastContext);
            }

            return "Options of " + LoadedSpell.Name;
        }

        // The skills of the other spell act at its own heightened steps. The options they offer are not those of this spell.
        private void TakeEffects(LifeSimSpellCastContext SpellCastContext)
        {
            List<string> ListOfferedChoice = new List<string>(SpellCastContext.ListCastChoice);
            int OwnHeightenSteps = SpellCastContext.HeightenSteps;
            SpellCastContext.HeightenSteps = LoadedSpell.GetHeightenSteps(SpellCastContext.CastRank);
            SpellCastContext.LastingSpell.RoundsLeft = new CastableSpell(SpellCastContext.LastingSpell.SpellUser, LoadedSpell).GetDurationRounds();
            foreach (BaseAutomaticSkill BorrowedSkill in LoadedSpell.ListActiveSkill)
            {
                BorrowedSkill.AddSkillEffectsToTarget(LifeSimRequirement.SpellCastRequirementName);
            }

            SpellCastContext.HeightenSteps = OwnHeightenSteps;
            SpellCastContext.ListCastChoice.Clear();
            SpellCastContext.ListCastChoice.AddRange(ListOfferedChoice);
        }

        protected override BaseEffect DoCopy()
        {
            SpellBorrowsOptionsEffect NewEffect = new SpellBorrowsOptionsEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect._Choices = _Choices;
            NewEffect.LoadedSpell = LoadedSpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBorrowsOptionsEffect CopyEffect = (SpellBorrowsOptionsEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            _Choices = CopyEffect._Choices;
            LoadedSpell = CopyEffect.LoadedSpell;
        }

        #region Properties

        [Category("Options")]
        [Description("Path of the other spell under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }

            set
            {
                _SpellPath = value;
            }
        }

        [Category("Options")]
        [Description("The options of the other spell this one offers, separated by commas. For a spell without options, the name its effects are offered under.")]
        [DefaultValue("")]
        public string Choices
        {
            get
            {
                return _Choices;
            }

            set
            {
                _Choices = value;
            }
        }

        #endregion
    }
}
