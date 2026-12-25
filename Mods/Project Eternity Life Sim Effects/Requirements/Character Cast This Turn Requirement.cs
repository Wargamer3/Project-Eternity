using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character already cast a spell with one of the traits during the turn in progress, whoever's turn it is, as a witch that casts a single hex each turn.
    public sealed class CharacterCastThisTurnRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public CharacterCastThisTurnRequirement()
            : this(null)
        {
        }

        public CharacterCastThisTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Cast This Turn", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override bool CanActivatePassive()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            if (Combat.CombatEncounter == null)
            {
                return false;
            }

            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Combat.CastsThisTurn.HasTrait(Combat.CombatEncounter.Fight, TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterCastThisTurnRequirement NewRequirement = new CharacterCastThisTurnRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterCastThisTurnRequirement CopyRequirement = (CharacterCastThisTurnRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Spell")]
        [Description("The traits of the spell, separated by |.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
            }
        }

        #endregion
    }
}
