using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lasting spell or action of that path the character used ends at once, as a rage it gives up to stay on its feet.
    public sealed class EndOwnSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim End Own Spell";

        private const int LastRounds = 3;

        private string _SpellPath = "";

        public EndOwnSpellEffect()
            : base(Name, false)
        {
        }

        public EndOwnSpellEffect(LifeSimCharacterParams Params)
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

        // The AI only gives up a spell that is about to end.
        public override bool PreviewForAI()
        {
            foreach (ActiveSpell OwnSpell in Params.BattleContext.Self.ActiveSpells.GetCastSpells())
            {
                if (string.Equals(OwnSpell.CastSpell.RelativePath, _SpellPath, StringComparison.OrdinalIgnoreCase) && OwnSpell.RoundsLeft > LastRounds)
                {
                    return false;
                }
            }

            return true;
        }

        protected override string DoExecuteEffect()
        {
            // Ending the spell writes in the battle context, which the next effects of the moment read.
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            MomentSelf.ActiveSpells.EndOwnSpells(_SpellPath);
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return "Ends a spell";
        }

        protected override BaseEffect DoCopy()
        {
            EndOwnSpellEffect NewEffect = new EndOwnSpellEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EndOwnSpellEffect CopyEffect = (EndOwnSpellEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
        }

        #region Properties

        [Category("Spell")]
        [Description("Path of the spell or action under Life Sim/Spells, without the extension.")]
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
