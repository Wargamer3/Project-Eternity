using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell makes an image that stands in the fight on the side of its user until a blow hits it. One that can strike acts when the spell is Sustained, as a summoned
    // creature. Give the spell Spell Can Be Disbelieved for creatures to see through it. Added at the Spell Cast moment.
    public sealed class SpellCallsImageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Calls Image";

        private string _ImageName = "Image";
        private string _LikenessPath = "";
        private CharacterAncestry.CharacterSizes _Size = CharacterAncestry.CharacterSizes.Medium;
        private int _SpeedFeet = 25;
        private SpellImageRules.Places _Place = SpellImageRules.Places.AreaCenters;
        private string _StrikeName = "";
        private int _StrikeDice = 3;
        private int _StrikeDieFace = 4;
        private int _StrikeDicePerRank = 1;
        private int _BodyCount = 1;
        private CharacterAncestry.CharacterSizes _BodySize = CharacterAncestry.CharacterSizes.Medium;
        private int _ShatterDifficulty = 0;
        private bool _SeenOnlyByAffected = false;
        private bool _SharesLife = false;

        public SpellCallsImageEffect()
            : base(Name, false)
        {
        }

        public SpellCallsImageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ImageName = BR.ReadString();
            _LikenessPath = BR.ReadString();
            _Size = (CharacterAncestry.CharacterSizes)BR.ReadByte();
            _SpeedFeet = BR.ReadInt32();
            _Place = (SpellImageRules.Places)BR.ReadByte();
            _StrikeName = BR.ReadString();
            _StrikeDice = BR.ReadInt32();
            _StrikeDieFace = BR.ReadInt32();
            _StrikeDicePerRank = BR.ReadInt32();
            _BodyCount = BR.ReadInt32();
            _BodySize = (CharacterAncestry.CharacterSizes)BR.ReadByte();
            _ShatterDifficulty = BR.ReadInt32();
            _SeenOnlyByAffected = BR.ReadBoolean();
            _SharesLife = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ImageName);
            BW.Write(_LikenessPath);
            BW.Write((byte)_Size);
            BW.Write(_SpeedFeet);
            BW.Write((byte)_Place);
            BW.Write(_StrikeName);
            BW.Write(_StrikeDice);
            BW.Write(_StrikeDieFace);
            BW.Write(_StrikeDicePerRank);
            BW.Write(_BodyCount);
            BW.Write((byte)_BodySize);
            BW.Write(_ShatterDifficulty);
            BW.Write(_SeenOnlyByAffected);
            BW.Write(_SharesLife);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            SpellImageRules Rules = new SpellImageRules(_ImageName, _LikenessPath, _Size, _SpeedFeet, _Place);
            Rules.StrikeName = _StrikeName;
            Rules.StrikeDice = _StrikeDice;
            Rules.StrikeDieFace = _StrikeDieFace;
            Rules.StrikeDicePerRank = _StrikeDicePerRank;
            Rules.BodyCount = _BodyCount;
            Rules.BodySize = _BodySize;
            Rules.ShatterDifficulty = _ShatterDifficulty;
            Rules.SeenOnlyByAffected = _SeenOnlyByAffected;
            Rules.SharesLife = _SharesLife;
            Params.SpellCastContext.Images = Rules;
            Params.SpellCastContext.ListFollowUp.Add(new SpellImageFollowUp(Rules));
            return "Makes " + _ImageName;
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellCallsImageEffect NewEffect = new SpellCallsImageEffect(Params);
            NewEffect._ImageName = _ImageName;
            NewEffect._LikenessPath = _LikenessPath;
            NewEffect._Size = _Size;
            NewEffect._SpeedFeet = _SpeedFeet;
            NewEffect._Place = _Place;
            NewEffect._StrikeName = _StrikeName;
            NewEffect._StrikeDice = _StrikeDice;
            NewEffect._StrikeDieFace = _StrikeDieFace;
            NewEffect._StrikeDicePerRank = _StrikeDicePerRank;
            NewEffect._BodyCount = _BodyCount;
            NewEffect._BodySize = _BodySize;
            NewEffect._ShatterDifficulty = _ShatterDifficulty;
            NewEffect._SeenOnlyByAffected = _SeenOnlyByAffected;
            NewEffect._SharesLife = _SharesLife;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCallsImageEffect CopyEffect = (SpellCallsImageEffect)Copy;
            _ImageName = CopyEffect._ImageName;
            _LikenessPath = CopyEffect._LikenessPath;
            _Size = CopyEffect._Size;
            _SpeedFeet = CopyEffect._SpeedFeet;
            _Place = CopyEffect._Place;
            _StrikeName = CopyEffect._StrikeName;
            _StrikeDice = CopyEffect._StrikeDice;
            _StrikeDieFace = CopyEffect._StrikeDieFace;
            _StrikeDicePerRank = CopyEffect._StrikeDicePerRank;
            _BodyCount = CopyEffect._BodyCount;
            _BodySize = CopyEffect._BodySize;
            _ShatterDifficulty = CopyEffect._ShatterDifficulty;
            _SeenOnlyByAffected = CopyEffect._SeenOnlyByAffected;
            _SharesLife = CopyEffect._SharesLife;
        }

        #region Properties

        [Category("Image")]
        [Description("The name of the image.")]
        [DefaultValue("Image")]
        public string ImageName
        {
            get
            {
                return _ImageName;
            }

            set
            {
                _ImageName = value;
            }
        }

        [Category("Image")]
        [Description("Path under Content/Life Sim/Bestiary of the creature it looks like. Empty for the spell user itself, with its Armor Class and its saves. The image of a creature has the DC of the spell as its Armor Class.")]
        [DefaultValue("")]
        public string LikenessPath
        {
            get
            {
                return _LikenessPath;
            }

            set
            {
                _LikenessPath = value;
            }
        }

        [Category("Image")]
        [Description("Its size, for the image of a creature.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Medium)]
        public CharacterAncestry.CharacterSizes Size
        {
            get
            {
                return _Size;
            }

            set
            {
                _Size = value;
            }
        }

        [Category("Image")]
        [Description("Its Speed in feet, for the image of a creature.")]
        [DefaultValue(25)]
        public int SpeedFeet
        {
            get
            {
                return _SpeedFeet;
            }

            set
            {
                _SpeedFeet = value;
            }
        }

        [Category("Image")]
        [Description("Where it stands: at the middle of each area the spell places, beside its user, or behind the target.")]
        [DefaultValue(SpellImageRules.Places.AreaCenters)]
        public SpellImageRules.Places Place
        {
            get
            {
                return _Place;
            }

            set
            {
                _Place = value;
            }
        }

        [Category("Strike")]
        [Description("The name of its Strike, made with the spell attack modifier, which deals nonlethal mental damage. Empty for an image that only stands there.")]
        [DefaultValue("")]
        public string StrikeName
        {
            get
            {
                return _StrikeName;
            }

            set
            {
                _StrikeName = value;
            }
        }

        [Category("Strike")]
        [Description("How many dice its Strike deals.")]
        [DefaultValue(3)]
        public int StrikeDice
        {
            get
            {
                return _StrikeDice;
            }

            set
            {
                _StrikeDice = value;
            }
        }

        [Category("Strike")]
        [Description("The faces of these dice.")]
        [DefaultValue(4)]
        public int StrikeDieFace
        {
            get
            {
                return _StrikeDieFace;
            }

            set
            {
                _StrikeDieFace = value;
            }
        }

        [Category("Strike")]
        [Description("Dice added for each rank above that of the spell.")]
        [DefaultValue(1)]
        public int StrikeDicePerRank
        {
            get
            {
                return _StrikeDicePerRank;
            }

            set
            {
                _StrikeDicePerRank = value;
            }
        }

        [Category("Troop")]
        [Description("How many bodies the image is made of, as a troop.")]
        [DefaultValue(1)]
        public int BodyCount
        {
            get
            {
                return _BodyCount;
            }

            set
            {
                _BodyCount = value;
            }
        }

        [Category("Troop")]
        [Description("The size of each body of a troop.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Medium)]
        public CharacterAncestry.CharacterSizes BodySize
        {
            get
            {
                return _BodySize;
            }

            set
            {
                _BodySize = value;
            }
        }

        [Category("End")]
        [Description("When one of several images is hit, the flat check for the others to stay. 0 when they all end.")]
        [DefaultValue(0)]
        public int ShatterDifficulty
        {
            get
            {
                return _ShatterDifficulty;
            }

            set
            {
                _ShatterDifficulty = value;
            }
        }

        [Category("Witnesses")]
        [Description("True when only the creatures the spell affects see it.")]
        [DefaultValue(false)]
        public bool SeenOnlyByAffected
        {
            get
            {
                return _SeenOnlyByAffected;
            }

            set
            {
                _SeenOnlyByAffected = value;
            }
        }

        [Category("End")]
        [Description("True for another self of the spell user: they have the same Hit Points, and a blow doesn't dispel it.")]
        [DefaultValue(false)]
        public bool SharesLife
        {
            get
            {
                return _SharesLife;
            }

            set
            {
                _SharesLife = value;
            }
        }

        #endregion
    }
}
