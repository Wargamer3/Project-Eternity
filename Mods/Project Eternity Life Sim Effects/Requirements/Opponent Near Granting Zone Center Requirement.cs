using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands within a distance of the middle of the zone of the spell that grants the action, as one that can touch the font there.
    public sealed class OpponentNearGrantingZoneCenterRequirement : LifeSimRequirement
    {
        private int _Feet = 5;

        public OpponentNearGrantingZoneCenterRequirement()
            : this(null)
        {
        }

        public OpponentNearGrantingZoneCenterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Near Granting Zone Center", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            ActiveSpell GrantingSpell = Params.SpellCastContext.GrantingSpell;
            return GrantingSpell != null && GrantingSpell.ListZone.Count > 0 && GrantingSpell.ListZone[0].IsNearCenter(Params.BattleContext.Opponent, _Feet);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentNearGrantingZoneCenterRequirement NewRequirement = new OpponentNearGrantingZoneCenterRequirement(Params);
            NewRequirement._Feet = _Feet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentNearGrantingZoneCenterRequirement CopyRequirement = (OpponentNearGrantingZoneCenterRequirement)Copy;
            _Feet = CopyRequirement._Feet;
        }

        #region Properties

        [Category("Effects")]
        [Description("The distance, in feet.")]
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
