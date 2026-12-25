using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of a reaction to an attack or to damage, which every creature of the fight is asked about, valid when the creature the attack targets or the effect
    // would damage stands as asked to the character: the character itself, an ally, either of them, a foe, or a companion of the character's own. A distance limits
    // how far that creature stands from the character, and a class which creature it is, as a familiar.
    public sealed class ThreatenedCreatureRequirement : LifeSimRequirement
    {
        public enum Relations : byte { Any, Self, Ally, SelfOrAlly, Enemy, OwnCompanion, Master }

        private Relations _Relation = Relations.Self;
        private int _DistanceFeet = 0;
        private string _ClassPath = "";

        public ThreatenedCreatureRequirement()
            : this(null)
        {
        }

        public ThreatenedCreatureRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Threatened Creature", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Relation = (Relations)BR.ReadByte();
            _DistanceFeet = BR.ReadInt32();
            _ClassPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Relation);
            BW.Write(_DistanceFeet);
            BW.Write(_ClassPath);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter ThreatenedCreature = Params.BattleContext.ThreatenedCreature;
            if (!HasRelation(Self, ThreatenedCreature))
            {
                return false;
            }

            if (_DistanceFeet > 0 && ThreatenedCreature != Self && CombatFrame.Distance(Self, ThreatenedCreature) > OverworldEncounter.GetReachUnits(Self, ThreatenedCreature, _DistanceFeet))
            {
                return false;
            }

            return _ClassPath.Length == 0 || ThreatenedCreature.Class.RelativePath == _ClassPath;
        }

        private bool HasRelation(PlayerCharacter Self, PlayerCharacter ThreatenedCreature)
        {
            CombatRelations FightRelations = Params.BattleContext.Fight.Relations;
            switch (_Relation)
            {
                case Relations.Self:
                    return ThreatenedCreature == Self;

                case Relations.Ally:
                    return FightRelations.IsAllied(Self, ThreatenedCreature);

                case Relations.SelfOrAlly:
                    return ThreatenedCreature == Self || FightRelations.IsAllied(Self, ThreatenedCreature);

                case Relations.Enemy:
                    return FightRelations.IsHostile(Self, ThreatenedCreature);

                case Relations.OwnCompanion:
                    return ThreatenedCreature.Combat.Owner == Self;

                case Relations.Master:
                    return Self.Combat.Owner == ThreatenedCreature;

                default:
                    return true;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            ThreatenedCreatureRequirement NewRequirement = new ThreatenedCreatureRequirement(Params);

            NewRequirement._Relation = _Relation;
            NewRequirement._DistanceFeet = _DistanceFeet;
            NewRequirement._ClassPath = _ClassPath;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ThreatenedCreatureRequirement CopyRequirement = (ThreatenedCreatureRequirement)Copy;

            _Relation = CopyRequirement._Relation;
            _DistanceFeet = CopyRequirement._DistanceFeet;
            _ClassPath = CopyRequirement._ClassPath;
        }

        #region Properties

        [Category("Threatened Creature")]
        [Description("How the creature the attack targets or the effect would damage stands to the character: any creature, the character itself, an ally, the character or an ally, a foe, "
            + "or a companion of the character's own.")]
        [DefaultValue(Relations.Self)]
        public Relations Relation
        {
            get
            {
                return _Relation;
            }
            set
            {
                _Relation = value;
            }
        }

        [Category("Threatened Creature")]
        [Description("The farthest that creature can stand from the character, in feet. 0 for any distance.")]
        [DefaultValue(0)]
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

        [Category("Threatened Creature")]
        [Description("The class that creature must have, as the familiar class of a companion. Empty for any class.")]
        [DefaultValue("")]
        public string ClassPath
        {
            get
            {
                return _ClassPath;
            }
            set
            {
                _ClassPath = value;
            }
        }

        #endregion
    }
}
