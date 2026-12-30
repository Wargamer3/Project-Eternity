using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while an ally of the character is dying near it.
    public sealed class CharacterNearDyingAllyRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 30;

        public CharacterNearDyingAllyRequirement()
            : this(null)
        {
        }

        public CharacterNearDyingAllyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Near Dying Ally", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Character = Params.BattleContext.Self;
            if (Character.Combat.CombatEncounter == null)
            {
                return false;
            }

            Skirmish Fight = Character.Combat.CombatEncounter.Fight;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != Character && Combatant.Combat.DyingValue > 0 && Fight.Relations.IsAlly(Combatant, Character)
                    && OverworldEncounter.IsWithinRange(Character, Combatant, _DistanceFeet))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterNearDyingAllyRequirement NewRequirement = new CharacterNearDyingAllyRequirement(Params);
            NewRequirement._DistanceFeet = _DistanceFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterNearDyingAllyRequirement CopyRequirement = (CharacterNearDyingAllyRequirement)Copy;
            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Character")]
        [Description("How near the ally must be, in feet.")]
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
