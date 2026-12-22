using System;
using System.IO;
using Microsoft.Xna.Framework;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands on the barrier of the spell, or within the reach of its standing sections, as a creature crossing a wall of light and not one
    // beside it. Destroyed: the sections that fell and left something, as rubble.
    public sealed class OpponentOnBarrierRequirement : LifeSimRequirement
    {
        private int _ReachFeet = 0;
        private bool _Destroyed = false;

        public OpponentOnBarrierRequirement()
            : this(null)
        {
        }

        public OpponentOnBarrierRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent On Barrier", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReachFeet = BR.ReadInt32();
            _Destroyed = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ReachFeet);
            BW.Write(_Destroyed);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            foreach (SpellBarrier RaisedBarrier in Params.SpellCastContext.LastingSpell.ListBarrier)
            {
                Vector3 OpponentPoint = RaisedBarrier.ToBarrierFrame(Opponent.Position, CombatFrame.FrameOf(Opponent));
                foreach (BarrierSection Section in RaisedBarrier.ListSection)
                {
                    bool IsPart = Section.IsDestroyed == _Destroyed && (!_Destroyed || Section.LeavesLeftover);
                    if (IsPart && Section.GetGroundDistance(OpponentPoint) <= PracticeMath.ToUnits(_ReachFeet))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentOnBarrierRequirement NewRequirement = new OpponentOnBarrierRequirement(Params);

            NewRequirement._ReachFeet = _ReachFeet;
            NewRequirement._Destroyed = _Destroyed;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentOnBarrierRequirement CopyRequirement = (OpponentOnBarrierRequirement)Copy;

            _ReachFeet = CopyRequirement._ReachFeet;
            _Destroyed = CopyRequirement._Destroyed;
        }

        #region Properties

        [Category("Barrier")]
        [Description("How far past the foot of the sections the opponent can stand: 0 for on the barrier itself.")]
        [DefaultValue(0)]
        public int ReachFeet
        {
            get
            {
                return _ReachFeet;
            }
            set
            {
                _ReachFeet = value;
            }
        }

        [Category("Barrier")]
        [Description("True for the sections that fell and left something, as rubble, instead of those standing.")]
        [DefaultValue(false)]
        public bool Destroyed
        {
            get
            {
                return _Destroyed;
            }
            set
            {
                _Destroyed = value;
            }
        }

        #endregion
    }
}
