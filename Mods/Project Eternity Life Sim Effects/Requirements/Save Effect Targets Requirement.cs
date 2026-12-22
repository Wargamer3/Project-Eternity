using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to a save, valid when the effect saved against targets a creature of the relation to the character, as the character and
    // one of its allies for a united defense, or targets none when Targeted is false, as an effect that doesn't affect the character.
    public sealed class SaveEffectTargetsRequirement : LifeSimRequirement
    {
        public enum Relations : byte { Self, Ally, Enemy }

        private Relations _Relation = Relations.Self;
        private bool _Targeted = true;

        public SaveEffectTargetsRequirement()
            : this(null)
        {
        }

        public SaveEffectTargetsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Effect Targets", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Relation = (Relations)BR.ReadByte();
            _Targeted = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Relation);
            BW.Write(_Targeted);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            CombatRelations FightRelations = Params.BattleContext.Fight.Relations;
            bool IsTargeted = false;
            foreach (PlayerCharacter EffectTarget in Params.SaveContext.Save.Effect.ListTarget)
            {
                IsTargeted |= HasRelation(FightRelations, Self, EffectTarget);
            }

            return IsTargeted == _Targeted;
        }

        private bool HasRelation(CombatRelations FightRelations, PlayerCharacter Self, PlayerCharacter EffectTarget)
        {
            switch (_Relation)
            {
                case Relations.Self:
                    return EffectTarget == Self;

                case Relations.Ally:
                    return EffectTarget != Self && FightRelations.IsAllied(Self, EffectTarget);

                default:
                    return FightRelations.IsHostile(Self, EffectTarget);
            }
        }

        public override BaseSkillRequirement Copy()
        {
            SaveEffectTargetsRequirement NewRequirement = new SaveEffectTargetsRequirement(Params);

            NewRequirement._Relation = _Relation;
            NewRequirement._Targeted = _Targeted;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveEffectTargetsRequirement CopyRequirement = (SaveEffectTargetsRequirement)Copy;

            _Relation = CopyRequirement._Relation;
            _Targeted = CopyRequirement._Targeted;
        }

        #region Properties

        [Category("Save")]
        [Description("The relation to the character of the creature the effect must target: the character itself, one of its allies, or one of its enemies.")]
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

        [Category("Save")]
        [Description("True when the effect must target such a creature, false when it must target none.")]
        [DefaultValue(true)]
        public bool Targeted
        {
            get
            {
                return _Targeted;
            }
            set
            {
                _Targeted = value;
            }
        }

        #endregion
    }
}
