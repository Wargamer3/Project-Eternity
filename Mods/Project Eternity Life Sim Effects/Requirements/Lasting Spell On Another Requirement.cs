using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when no lasting cast of the spell or action by the character is at the opponent, as for a foe that isn't the one it studies.
    public sealed class LastingSpellOnAnotherRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";

        public LastingSpellOnAnotherRequirement()
            : this(null)
        {
        }

        public LastingSpellOnAnotherRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Lasting Spell On Another", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent != null && !Params.BattleContext.Self.ActiveSpells.HasCastAt(_SpellPath, Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            LastingSpellOnAnotherRequirement NewRequirement = new LastingSpellOnAnotherRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            LastingSpellOnAnotherRequirement CopyRequirement = (LastingSpellOnAnotherRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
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
