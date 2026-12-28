using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the creature the spell reaches stands near the middle of one of the areas of the cast, as under a falling star. Goes with the Spell Creature Reached
    // moment.
    public sealed class OpponentNearAreaCenterRequirement : LifeSimRequirement
    {
        private int _Feet = 10;
        private bool _Excluded = false;

        public OpponentNearAreaCenterRequirement()
            : this(null)
        {
        }

        public OpponentNearAreaCenterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Near Area Center", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Feet);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            SpellDamageArea CastArea = Params.SpellCastContext.LastingSpell.CastArea;
            // Before the area is placed, as while the AI weighs the cast, the creature is the one it would be aimed at.
            if (CastArea == null)
            {
                return !_Excluded;
            }

            foreach (SpellDamageArea PlacedArea in CastArea.GetPieces())
            {
                if (PlacedArea.CreateWithSize(PracticeMath.ToUnits(_Feet)).Contains(Params.BattleContext.Opponent))
                {
                    return !_Excluded;
                }
            }

            return _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentNearAreaCenterRequirement NewRequirement = new OpponentNearAreaCenterRequirement(Params);
            NewRequirement._Feet = _Feet;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentNearAreaCenterRequirement CopyRequirement = (OpponentNearAreaCenterRequirement)Copy;
            _Feet = CopyRequirement._Feet;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Area")]
        [Description("How far from the middle the creature can stand, in feet.")]
        [DefaultValue(10)]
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

        [Category("Area")]
        [Description("True when the creature must stand farther.")]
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
