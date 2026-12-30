using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the cast is aimed at creatures, or when it isn't, as a wall.
    public sealed class CastAimsAtCreatureRequirement : LifeSimRequirement
    {
        private bool _AimsAtCreature = true;

        public CastAimsAtCreatureRequirement()
            : this(null)
        {
        }

        public CastAimsAtCreatureRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Cast Aims At Creature", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AimsAtCreature = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_AimsAtCreature);
        }

        public override bool CanActivatePassive()
        {
            return (Params.SpellCastContext.CastSpell.TargetType != Spell.TargetTypes.None) == _AimsAtCreature;
        }

        public override BaseSkillRequirement Copy()
        {
            CastAimsAtCreatureRequirement NewRequirement = new CastAimsAtCreatureRequirement(Params);
            NewRequirement._AimsAtCreature = _AimsAtCreature;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CastAimsAtCreatureRequirement CopyRequirement = (CastAimsAtCreatureRequirement)Copy;
            _AimsAtCreature = CopyRequirement._AimsAtCreature;
        }

        #region Properties

        [Category("Cast")]
        [Description("True for a cast that is aimed at creatures, false for the others.")]
        [DefaultValue(true)]
        public bool AimsAtCreature
        {
            get
            {
                return _AimsAtCreature;
            }
            set
            {
                _AimsAtCreature = value;
            }
        }

        #endregion
    }
}
