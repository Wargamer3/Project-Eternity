using System.IO;
using Microsoft.Xna.Framework;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the user of the spell now stands at least this far from where it stood when it cast it, as at the end of a charge. The height doesn't count.
    public sealed class SpellUserMovedRequirement : LifeSimRequirement
    {
        // A Stride of its whole Speed can measure slightly less.
        private const float MeasureToleranceFeet = .5f;

        private int _Feet = 20;

        public SpellUserMovedRequirement()
            : this(null)
        {
        }

        public SpellUserMovedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell User Moved", Params)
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
            ActiveSpell MovingSpell = Params.SpellCastContext.LastingSpell;
            if (MovingSpell == null || MovingSpell.UserPlaceAtCast == null)
            {
                return false;
            }

            Vector3 Offset = MovingSpell.SpellUser.Position - MovingSpell.UserPlaceAtCast.GetPointFor(MovingSpell.SpellUser);
            return new Vector2(Offset.X, Offset.Y).Length() >= PracticeMath.ToUnits(_Feet - MeasureToleranceFeet);
        }

        public override BaseSkillRequirement Copy()
        {
            SpellUserMovedRequirement NewRequirement = new SpellUserMovedRequirement(Params);
            NewRequirement._Feet = _Feet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellUserMovedRequirement CopyRequirement = (SpellUserMovedRequirement)Copy;
            _Feet = CopyRequirement._Feet;
        }

        #region Properties

        [Category("Move")]
        [Description("The distance in feet.")]
        [DefaultValue(20)]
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
