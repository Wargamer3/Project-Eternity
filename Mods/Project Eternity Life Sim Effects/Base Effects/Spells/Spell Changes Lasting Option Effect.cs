using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user changes the option of a spell it cast that still lasts for another one, as one shape for another. The spell goes on for the time it had left, or for the time of
    // the new option when it is shorter. Added at the Spell Cast moment of an action.
    public sealed class SpellChangesLastingOptionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Changes Lasting Option";

        private string _SpellPath = "";

        public SpellChangesLastingOptionEffect()
            : base(Name, false)
        {
        }

        public SpellChangesLastingOptionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            foreach (ActiveSpell OwnSpell in SpellCastContext.LastingSpell.SpellUser.ActiveSpells.GetCastSpells())
            {
                if (OwnSpell.CastSpell.RelativePath == _SpellPath)
                {
                    ChangeOption(SpellCastContext, OwnSpell);
                    return "Changes the option of a spell";
                }
            }

            return "No such spell";
        }

        private void ChangeOption(LifeSimSpellCastContext SpellCastContext, ActiveSpell OwnSpell)
        {
            foreach (string OtherChoice in GetOptions(OwnSpell))
            {
                if (OtherChoice != OwnSpell.Choice)
                {
                    SpellCastContext.ListCastChoice.Add(OtherChoice);
                }
            }

            if (SpellCastContext.ListCastChoice.Contains(SpellCastContext.Choice))
            {
                SpellCastContext.ListFollowUp.Add(new SpellOptionChangeFollowUp(OwnSpell, SpellCastContext.Choice));
            }
        }

        // The options the spell offered at the rank it was cast.
        private List<string> GetOptions(ActiveSpell OwnSpell)
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            List<string> ListOption = new List<string>(OwnSpell.SourceCastableSpell.Prepare(OwnSpell.CastRank, OwnSpell.ActionsSpent, null).ListCastChoice);
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return ListOption;
        }

        protected override BaseEffect DoCopy()
        {
            SpellChangesLastingOptionEffect NewEffect = new SpellChangesLastingOptionEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellChangesLastingOptionEffect CopyEffect = (SpellChangesLastingOptionEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
        }

        #region Properties

        [Category("Options")]
        [Description("Path of the lasting spell under Life Sim/Spells, without the extension.")]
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

        #endregion
    }
}
