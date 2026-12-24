using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character stands on the ground or beside a wall, as one that anchors its weapon in it.
    public sealed class CharacterBesideSurfaceRequirement : LifeSimRequirement
    {
        private int _ReachFeet = 5;

        public CharacterBesideSurfaceRequirement()
            : this(null)
        {
        }

        public CharacterBesideSurfaceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Beside Surface", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReachFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ReachFeet);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            return LandingSpace.StandsOnGround(Self, PracticeMath.ToUnits(_ReachFeet)) || WallContact.IsBesideWall(Params.BattleContext.Fight, Self, _ReachFeet);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterBesideSurfaceRequirement NewRequirement = new CharacterBesideSurfaceRequirement(Params);
            NewRequirement._ReachFeet = _ReachFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterBesideSurfaceRequirement CopyRequirement = (CharacterBesideSurfaceRequirement)Copy;
            _ReachFeet = CopyRequirement._ReachFeet;
        }

        #region Properties

        [Category("Character")]
        [Description("How far from the space of the character the surface can be.")]
        [DefaultValue(5)]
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

        #endregion
    }
}
