using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell calls a being for a moment, where its user aims it: the being takes its first actions as it arrives, stands there until the end of the next turn of the
    // spell
    // user, then moves, takes its last actions and departs. Its actions start from it, at the rank and with the DC of the spell. Added at the Spell Cast moment, once for
    // each
    // option of a spell that offers several beings.
    public sealed class SpellIncarnateBeingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Incarnate Being";

        private string _BeingName = "";
        private string _Likeness = "";
        private CharacterAncestry.CharacterSizes _Size = CharacterAncestry.CharacterSizes.Huge;
        private int _SpeedFeet = 30;
        private bool _Flies = false;
        private bool _ReturnsToSpellUser = false;
        private bool _RunsAlongLines = false;
        private int _BodyCount = 1;
        private CharacterAncestry.CharacterSizes _BodySize = CharacterAncestry.CharacterSizes.Medium;
        private string _ArrivalPaths = "";
        private string _DeparturePaths = "";

        public SpellIncarnateBeingEffect()
            : base(Name, false)
        {
        }

        public SpellIncarnateBeingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BeingName = BR.ReadString();
            _Likeness = BR.ReadString();
            _Size = (CharacterAncestry.CharacterSizes)BR.ReadByte();
            _SpeedFeet = BR.ReadInt32();
            _Flies = BR.ReadBoolean();
            _ReturnsToSpellUser = BR.ReadBoolean();
            _RunsAlongLines = BR.ReadBoolean();
            _BodyCount = BR.ReadInt32();
            _BodySize = (CharacterAncestry.CharacterSizes)BR.ReadByte();
            _ArrivalPaths = BR.ReadString();
            _DeparturePaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BeingName);
            BW.Write(_Likeness);
            BW.Write((byte)_Size);
            BW.Write(_SpeedFeet);
            BW.Write(_Flies);
            BW.Write(_ReturnsToSpellUser);
            BW.Write(_RunsAlongLines);
            BW.Write(_BodyCount);
            BW.Write((byte)_BodySize);
            BW.Write(_ArrivalPaths);
            BW.Write(_DeparturePaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            IncarnateRules Rules = new IncarnateRules(_BeingName, _Likeness, _Size, _SpeedFeet, _Flies, _ReturnsToSpellUser, _RunsAlongLines, _BodyCount, _BodySize);
            Rules.ListArrivalPath.AddRange(_ArrivalPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Rules.ListDeparturePath.AddRange(_DeparturePaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.Incarnate = Rules;
            // The spell is aimed at the ground the being takes.
            SpellCastContext.Area = Spell.Areas.Burst;
            SpellCastContext.AreaFeet = Convert.ToInt32(MathF.Ceiling(CharacterSize.GetSpaceRadiusUnits(_Size) / PracticeMath.ToUnits(1f)));
            SpellCastContext.LastingSpell.SummonsCreature = true;
            SpellCastContext.LastingSpell.EndsWithFight = true;
            SpellCastContext.ListFollowUp.Add(new SpellIncarnateArrivalFollowUp(Rules));
            return "Calls " + _BeingName;
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellIncarnateBeingEffect NewEffect = new SpellIncarnateBeingEffect(Params);
            NewEffect._BeingName = _BeingName;
            NewEffect._Likeness = _Likeness;
            NewEffect._Size = _Size;
            NewEffect._SpeedFeet = _SpeedFeet;
            NewEffect._Flies = _Flies;
            NewEffect._ReturnsToSpellUser = _ReturnsToSpellUser;
            NewEffect._RunsAlongLines = _RunsAlongLines;
            NewEffect._BodyCount = _BodyCount;
            NewEffect._BodySize = _BodySize;
            NewEffect._ArrivalPaths = _ArrivalPaths;
            NewEffect._DeparturePaths = _DeparturePaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellIncarnateBeingEffect CopyEffect = (SpellIncarnateBeingEffect)Copy;
            _BeingName = CopyEffect._BeingName;
            _Likeness = CopyEffect._Likeness;
            _Size = CopyEffect._Size;
            _SpeedFeet = CopyEffect._SpeedFeet;
            _Flies = CopyEffect._Flies;
            _ReturnsToSpellUser = CopyEffect._ReturnsToSpellUser;
            _RunsAlongLines = CopyEffect._RunsAlongLines;
            _BodyCount = CopyEffect._BodyCount;
            _BodySize = CopyEffect._BodySize;
            _ArrivalPaths = CopyEffect._ArrivalPaths;
            _DeparturePaths = CopyEffect._DeparturePaths;
        }

        #region Properties

        [Category("Being")]
        [Description("The name of the being, as the fight log shows it.")]
        [DefaultValue("")]
        public string BeingName
        {
            get
            {
                return _BeingName;
            }

            set
            {
                _BeingName = value;
            }
        }

        [Category("Being")]
        [Description("The path of the bestiary creature whose body the being has. Empty for a being nobody sees.")]
        [DefaultValue("")]
        public string Likeness
        {
            get
            {
                return _Likeness;
            }

            set
            {
                _Likeness = value;
            }
        }

        [Category("Being")]
        [Description("The size of the being, which its actions start around.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Huge)]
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

        [Category("Being")]
        [Description("How far it moves before it departs, in feet. 0 for a being that stays where it arrived.")]
        [DefaultValue(30)]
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

        [Category("Being")]
        [Description("True for a being that flies as it moves.")]
        [DefaultValue(false)]
        public bool Flies
        {
            get
            {
                return _Flies;
            }

            set
            {
                _Flies = value;
            }
        }

        [Category("Being")]
        [Description("True for a being that comes back to the spell user as it departs: its last actions start from the spell user.")]
        [DefaultValue(false)]
        public bool ReturnsToSpellUser
        {
            get
            {
                return _ReturnsToSpellUser;
            }

            set
            {
                _ReturnsToSpellUser = value;
            }
        }

        [Category("Being")]
        [Description("True for a being that runs along the lines of its last actions, as a herd over those in its way.")]
        [DefaultValue(false)]
        public bool RunsAlongLines
        {
            get
            {
                return _RunsAlongLines;
            }

            set
            {
                _RunsAlongLines = value;
            }
        }

        [Category("Being")]
        [Description("How many bodies it is made of, as an army that fights as one.")]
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

        [Category("Being")]
        [Description("The size of each body of an army. A single body has the size of the being.")]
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

        [Category("Actions")]
        [Description("The paths of the actions it takes as it arrives, separated by |. Their areas don't overlap.")]
        [DefaultValue("")]
        public string ArrivalPaths
        {
            get
            {
                return _ArrivalPaths;
            }

            set
            {
                _ArrivalPaths = value;
            }
        }

        [Category("Actions")]
        [Description("The paths of the actions it takes as it departs, separated by |. Their areas don't overlap.")]
        [DefaultValue("")]
        public string DeparturePaths
        {
            get
            {
                return _DeparturePaths;
            }

            set
            {
                _DeparturePaths = value;
            }
        }

        #endregion
    }
}
