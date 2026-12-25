using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a creature a lasting cast of the character is at stands near the character, whoever its opponent is.
    public sealed class LastingSpellTargetNearRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";
        private int _DistanceFeet = 30;

        public LastingSpellTargetNearRequirement()
            : this(null)
        {
        }

        public LastingSpellTargetNearRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Lasting Spell Target Near", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            if (Self.Combat.CombatEncounter == null)
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Self.Combat.CombatEncounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Self.ActiveSpells.HasCastAt(_SpellPath, Combatant) && OverworldEncounter.IsWithinRange(Self, Combatant, _DistanceFeet))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            LastingSpellTargetNearRequirement NewRequirement = new LastingSpellTargetNearRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            NewRequirement._DistanceFeet = _DistanceFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            LastingSpellTargetNearRequirement CopyRequirement = (LastingSpellTargetNearRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
            _DistanceFeet = CopyRequirement._DistanceFeet;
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
        [Description("How near the creature must be, in feet.")]
        [DefaultValue(30)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
