using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a spell or an action the character used on the creature still lasts, as Hunt Prey on its prey.
    public sealed class LastingSpellTargetRequirement : LifeSimRequirement
    {
        public enum TargetRoles : byte { Opponent, ThreatenedCreature }

        private string _SpellPath = "";
        private TargetRoles _Role = TargetRoles.Opponent;

        public LastingSpellTargetRequirement()
            : this(null)
        {
        }

        public LastingSpellTargetRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Lasting Spell Target", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _Role = (TargetRoles)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write((byte)_Role);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter ComparedCreature = Params.BattleContext.Opponent;
            if (_Role == TargetRoles.ThreatenedCreature)
            {
                ComparedCreature = Params.BattleContext.ThreatenedCreature;
            }

            if (ComparedCreature == null)
            {
                return false;
            }

            StrikeRoll Roll = Params.BattleContext.Roll;
            if (Roll != null && Roll.AIPreviewedSpell != null && Roll.AIPreviewedSpell.IsCastAt(_SpellPath, ComparedCreature))
            {
                return true;
            }

            return Params.BattleContext.Self.ActiveSpells.HasCastAt(_SpellPath, ComparedCreature);
        }

        public override BaseSkillRequirement Copy()
        {
            LastingSpellTargetRequirement NewRequirement = new LastingSpellTargetRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            NewRequirement._Role = _Role;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            LastingSpellTargetRequirement CopyRequirement = (LastingSpellTargetRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
            _Role = CopyRequirement._Role;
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

        [Category("Spell")]
        [Description("The creature it was used on: the opponent, or the creature that is attacked, hurt or saves.")]
        [DefaultValue(TargetRoles.Opponent)]
        public TargetRoles Role
        {
            get
            {
                return _Role;
            }
            set
            {
                _Role = value;
            }
        }

        #endregion
    }
}
