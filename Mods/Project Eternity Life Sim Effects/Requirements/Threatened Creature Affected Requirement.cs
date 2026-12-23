using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of a lasting spell about damage, valid when the creature damaged is another one the spell affects, as the enemy healed along with it.
    public sealed class ThreatenedCreatureAffectedRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public ThreatenedCreatureAffectedRequirement()
            : this(null)
        {
        }

        public ThreatenedCreatureAffectedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Threatened Creature Affected", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter ThreatenedCreature = Params.BattleContext.ThreatenedCreature;
            bool IsAffected = ThreatenedCreature != Params.BattleContext.Opponent && Params.SpellCastContext.LastingSpell.ListAffected.Contains(ThreatenedCreature);
            return IsAffected != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            ThreatenedCreatureAffectedRequirement NewRequirement = new ThreatenedCreatureAffectedRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ThreatenedCreatureAffectedRequirement CopyRequirement = (ThreatenedCreatureAffectedRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Threatened Creature")]
        [Description("True for a creature the spell does not affect.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
