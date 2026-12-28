using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is an image one of the character's own spells keeps in the fight, any of them or the one of a spell.
    public sealed class OpponentIsOwnImageRequirement : LifeSimRequirement
    {
        private string _SpellName = "";

        public OpponentIsOwnImageRequirement()
            : this(null)
        {
        }

        public OpponentIsOwnImageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Is Own Image", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellName);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (!Opponent.Combat.IsImage || Opponent.Combat.Owner != Params.BattleContext.Self)
            {
                return false;
            }

            return string.IsNullOrEmpty(_SpellName) || Opponent.ActiveSpells.SummoningSpell.CastSpell.Name == _SpellName;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentIsOwnImageRequirement NewRequirement = new OpponentIsOwnImageRequirement(Params);
            NewRequirement._SpellName = _SpellName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentIsOwnImageRequirement CopyRequirement = (OpponentIsOwnImageRequirement)Copy;
            _SpellName = CopyRequirement._SpellName;
        }

        #region Properties

        [Category("Spell")]
        [Description("Name of the spell that keeps the image, such as Bilocation. Leave empty for any spell.")]
        [DefaultValue("")]
        public string SpellName
        {
            get
            {
                return _SpellName;
            }

            set
            {
                _SpellName = value;
            }
        }

        #endregion
    }
}
