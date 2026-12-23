using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands within a distance of the middle of a zone of the spell, as one beside the crack that pulls everything in.
    public sealed class OpponentNearZoneCenterRequirement : LifeSimRequirement
    {
        private int _Feet = 5;

        public OpponentNearZoneCenterRequirement()
            : this(null)
        {
        }

        public OpponentNearZoneCenterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Near Zone Center", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Feet);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (Opponent == null)
            {
                return false;
            }

            foreach (SpellZone LastingZone in Params.SpellCastContext.LastingSpell.ListZone)
            {
                if (LastingZone.IsNearCenter(Opponent, _Feet))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentNearZoneCenterRequirement NewRequirement = new OpponentNearZoneCenterRequirement(Params);
            NewRequirement._Feet = _Feet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentNearZoneCenterRequirement CopyRequirement = (OpponentNearZoneCenterRequirement)Copy;
            _Feet = CopyRequirement._Feet;
        }

        #region Properties

        [Category("Zone")]
        [Description("The distance, in feet, from the middle of the zone.")]
        [DefaultValue(5)]
        public int Feet
        {
            get
            {
                return _Feet;
            }
            set
            {
                _Feet = value;
            }
        }

        #endregion
    }
}
