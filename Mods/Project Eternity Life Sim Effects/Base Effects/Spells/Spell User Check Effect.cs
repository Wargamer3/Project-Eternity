using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user makes a check against each foe the cast reaches, as Perception to foresee its moves or Intimidation to frighten it. The degree gives the conditions of
    // the spell and what it gives on a result, and the Spell Save Result requirement reads it while the spell lasts. For a spell without a defense, added at the Spell Cast
    // moment.
    public sealed class SpellUserCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Check";

        private string _RolledSkill = "";
        private PlayerCharacter.CharacterStats _SkillAttribute = PlayerCharacter.CharacterStats.CHA;
        private bool _RollsOnce = false;
        private string _Defense = "Will";
        private string _SkillProficiency = "";
        private bool _FailureSucceeds = false;

        public SpellUserCheckEffect()
            : base(Name, false)
        {
        }

        public SpellUserCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RolledSkill = BR.ReadString();
            _SkillAttribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
            _RollsOnce = BR.ReadBoolean();
            _Defense = BR.ReadString();
            _SkillProficiency = BR.ReadString();
            _FailureSucceeds = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RolledSkill);
            BW.Write((byte)_SkillAttribute);
            BW.Write(_RollsOnce);
            BW.Write(_Defense);
            BW.Write(_SkillProficiency);
            BW.Write(_FailureSucceeds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck = new SpellUserCheck(Params.BattleContext.Self, _RolledSkill, _SkillAttribute, _Defense, _SkillProficiency, _FailureSucceeds, _RollsOnce);
            SpellUserCheck UserCheck = Params.SpellCastContext.Outcome.UserCheck;
            UserCheck.ActionName = Params.SpellCastContext.CastSpell.Name;
            // The user of an action can know a skill that stands for the one it asks for.
            if (Params.SpellCastContext.CastSpell.IsAction())
            {
                foreach (string SubstitutePath in Params.BattleContext.Self.Combat.GetSubstituteSkills(_RolledSkill))
                {
                    UserCheck.OfferSkill(SubstitutePath, 0, 0);
                }
            }

            if (_RolledSkill.Length > 0)
            {
                return _RolledSkill + " check";
            }

            return "Perception check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserCheckEffect NewEffect = new SpellUserCheckEffect(Params);
            NewEffect._RolledSkill = _RolledSkill;
            NewEffect._SkillAttribute = _SkillAttribute;
            NewEffect._RollsOnce = _RollsOnce;
            NewEffect._Defense = _Defense;
            NewEffect._SkillProficiency = _SkillProficiency;
            NewEffect._FailureSucceeds = _FailureSucceeds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUserCheckEffect CopyEffect = (SpellUserCheckEffect)Copy;
            _RolledSkill = CopyEffect._RolledSkill;
            _SkillAttribute = CopyEffect._SkillAttribute;
            _RollsOnce = CopyEffect._RollsOnce;
            _Defense = CopyEffect._Defense;
            _SkillProficiency = CopyEffect._SkillProficiency;
            _FailureSucceeds = CopyEffect._FailureSucceeds;
        }

        #region Properties

        [Category("Check")]
        [Description("The skill the spell user rolls, by its name, such as Intimidation. Empty for a Perception check.")]
        [DefaultValue("")]
        public string RolledSkill
        {
            get
            {
                return _RolledSkill;
            }
            set
            {
                _RolledSkill = value;
            }
        }

        [Category("Check")]
        [Description("The attribute that is all the spell user adds to a skill it is not trained in.")]
        [DefaultValue(PlayerCharacter.CharacterStats.CHA)]
        public PlayerCharacter.CharacterStats SkillAttribute
        {
            get
            {
                return _SkillAttribute;
            }
            set
            {
                _SkillAttribute = value;
            }
        }

        [Category("Check")]
        [Description("The check is rolled once and compared to the DC of every creature, instead of rolled against each.")]
        [DefaultValue(false)]
        public bool RollsOnce
        {
            get
            {
                return _RollsOnce;
            }
            set
            {
                _RollsOnce = value;
            }
        }

        [Category("Difficulty")]
        [Description("What the DC the check is against comes from: Perception, a save by its name, such as Will, or Level for the standard DC of the level of the foe.")]
        [DefaultValue("Will")]
        public string Defense
        {
            get
            {
                return _Defense;
            }
            set
            {
                _Defense = value;
            }
        }

        [Category("Difficulty")]
        [Description("A skill proficiency path. A foe trained in it uses its DC when it is higher. Empty for the defense only.")]
        [DefaultValue("")]
        public string SkillProficiency
        {
            get
            {
                return _SkillProficiency;
            }
            set
            {
                _SkillProficiency = value;
            }
        }

        [Category("Result")]
        [Description("A failure counts as a success. A critical failure stays one.")]
        [DefaultValue(false)]
        public bool FailureSucceeds
        {
            get
            {
                return _FailureSucceeds;
            }
            set
            {
                _FailureSucceeds = value;
            }
        }

        #endregion
    }
}
