using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when an enemy of the character stands within the distance.
    public sealed class CharacterNearEnemyRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 5;

        public CharacterNearEnemyRequirement()
            : this(null)
        {
        }

        public CharacterNearEnemyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Near Enemy", Params)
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
            return GetEnemiesWithin(Params.BattleContext.Self, _DistanceFeet).Count > 0;
        }

        public static List<PlayerCharacter> GetEnemiesWithin(PlayerCharacter Character, int DistanceFeet)
        {
            List<PlayerCharacter> ListNearEnemy = new List<PlayerCharacter>();
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return ListNearEnemy;
            }

            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Encounter.Fight.Relations.IsHostile(Character, Combatant)
                    && CombatFrame.Distance(Character, Combatant) <= OverworldEncounter.GetReachUnits(Character, Combatant, DistanceFeet))
                {
                    ListNearEnemy.Add(Combatant);
                }
            }

            return ListNearEnemy;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterNearEnemyRequirement NewRequirement = new CharacterNearEnemyRequirement(Params);
            NewRequirement._DistanceFeet = _DistanceFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterNearEnemyRequirement CopyRequirement = (CharacterNearEnemyRequirement)Copy;
            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Distance")]
        [Description("The farthest the enemy can stand from the character, in feet.")]
        [DefaultValue(5)]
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
