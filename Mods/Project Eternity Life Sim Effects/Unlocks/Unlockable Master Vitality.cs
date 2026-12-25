using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A companion that lives by its master's life, as a spirit bound to it: it has no Hit Points of its own, and both share the attacks they make on a turn and their reaction.
    // In a fight, it goes away when it falls or goes farther from its master than the tether.
    public sealed class UnlockableMasterVitality : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Master Vitality";

        private int _TetherFeet = 100;

        public UnlockableMasterVitality()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.ShareVitality(Params.Owner.Combat.Owner);
            Params.Owner.Combat.MasterTetherFeet = _TetherFeet;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_TetherFeet);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableMasterVitality NewUnlockable = new UnlockableMasterVitality();
            NewUnlockable._TetherFeet = _TetherFeet;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableMasterVitality NewUnlockable = new UnlockableMasterVitality();
            NewUnlockable._TetherFeet = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Master Vitality")]
        [Description("How far from its master the companion can be in a fight, in feet: farther, it goes away. 0 for no limit.")]
        [DefaultValue(100)]
        public int TetherFeet
        {
            get
            {
                return _TetherFeet;
            }

            set
            {
                _TetherFeet = value;
            }
        }

        #endregion
    }
}
