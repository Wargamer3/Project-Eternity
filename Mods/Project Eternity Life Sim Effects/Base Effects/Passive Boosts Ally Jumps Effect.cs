using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When an ally beside the character attempts a High Jump or a Long Jump, the character spends its reaction to help: a circumstance bonus to the check equal to its rank
    // in a skill, and a longer jump on a success. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveBoostsAllyJumpsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Boosts Ally Jumps";

        private string _ReactionName = "Bounce Boost";
        private string _SkillName = "Athletics";
        private int _HighFeet = 2;
        private int _LongFeet = 5;

        public PassiveBoostsAllyJumpsEffect()
            : base(Name, false)
        {
        }

        public PassiveBoostsAllyJumpsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReactionName = BR.ReadString();
            _SkillName = BR.ReadString();
            _HighFeet = BR.ReadInt32();
            _LongFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ReactionName);
            BW.Write(_SkillName);
            BW.Write(_HighFeet);
            BW.Write(_LongFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.AllyJumpBoost = new JumpBoost(_ReactionName, _SkillName, _HighFeet, _LongFeet);
            return "Boosts the jumps of allies";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveBoostsAllyJumpsEffect NewEffect = new PassiveBoostsAllyJumpsEffect(Params);
            NewEffect._ReactionName = _ReactionName;
            NewEffect._SkillName = _SkillName;
            NewEffect._HighFeet = _HighFeet;
            NewEffect._LongFeet = _LongFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveBoostsAllyJumpsEffect CopyEffect = (PassiveBoostsAllyJumpsEffect)Copy;
            _ReactionName = CopyEffect._ReactionName;
            _SkillName = CopyEffect._SkillName;
            _HighFeet = CopyEffect._HighFeet;
            _LongFeet = CopyEffect._LongFeet;
        }

        #region Properties

        [Category("Passive")]
        [Description("The name the reaction is spent and told under.")]
        [DefaultValue("Bounce Boost")]
        public string ReactionName
        {
            get
            {
                return _ReactionName;
            }

            set
            {
                _ReactionName = value;
            }
        }

        [Category("Passive")]
        [Description("The skill whose rank gives the bonus: 1 for trained, up to 4 for legendary.")]
        [DefaultValue("Athletics")]
        public string SkillName
        {
            get
            {
                return _SkillName;
            }

            set
            {
                _SkillName = value;
            }
        }

        [Category("Passive")]
        [Description("How much higher a successful High Jump goes, in feet.")]
        [DefaultValue(2)]
        public int HighFeet
        {
            get
            {
                return _HighFeet;
            }

            set
            {
                _HighFeet = value;
            }
        }

        [Category("Passive")]
        [Description("How much farther a successful Long Jump goes, in feet.")]
        [DefaultValue(5)]
        public int LongFeet
        {
            get
            {
                return _LongFeet;
            }

            set
            {
                _LongFeet = value;
            }
        }

        #endregion
    }
}
