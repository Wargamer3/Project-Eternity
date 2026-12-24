using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetNotScrollAttackRequirement : SorcererStreetRequirement
    {
        public enum Targets { Self, Opponent }

        private Targets _Target;

        public SorcererStreetNotScrollAttackRequirement()
            : this(null)
        {
        }

        public SorcererStreetNotScrollAttackRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Not Scroll Attack", Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
        }

        public override bool CanActivatePassive()
        {
            BattleCreatureInfo Attacker = Params.GlobalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                Attacker = Params.GlobalContext.OpponentCreature;
            }

            if (Attacker.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).ScrollAttack)
            {
                return false;
            }

            ItemCard EquippedItem = Attacker.Item as ItemCard;
            return EquippedItem == null || EquippedItem.ItemType != ItemCard.ItemTypes.Scrolls;
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetNotScrollAttackRequirement NewRequirement = new SorcererStreetNotScrollAttackRequirement(Params);

            NewRequirement._Target = _Target;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetNotScrollAttackRequirement CopyRequirement = (SorcererStreetNotScrollAttackRequirement)Copy;

            _Target = CopyRequirement._Target;
        }

        #region Properties

        [Category("Effects"),
        Description("The creature whose attack must not be a scroll."),
        DefaultValue(Targets.Self)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        #endregion
    }
}
