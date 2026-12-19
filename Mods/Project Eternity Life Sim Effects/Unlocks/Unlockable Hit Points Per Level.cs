using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hit Points the character gains for each of its levels, on top of its ancestry and class, such as a tough familiar's 2 per level.
    public class UnlockableHitPointsPerLevel : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Hit Points Per Level";

        private int _HitPointsPerLevel = 1;

        public UnlockableHitPointsPerLevel()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.ExtraHitPointsPerLevel += _HitPointsPerLevel;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_HitPointsPerLevel);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableHitPointsPerLevel { _HitPointsPerLevel = _HitPointsPerLevel };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableHitPointsPerLevel { _HitPointsPerLevel = BR.ReadInt32() };
        }

        #region Properties

        [Category("Hit Points Per Level")]
        [Description("Hit Points added to the character's maximum for each of its levels.")]
        [DefaultValue(1)]
        public int HitPointsPerLevel
        {
            get
            {
                return _HitPointsPerLevel;
            }

            set
            {
                _HitPointsPerLevel = value;
            }
        }

        #endregion
    }
}
