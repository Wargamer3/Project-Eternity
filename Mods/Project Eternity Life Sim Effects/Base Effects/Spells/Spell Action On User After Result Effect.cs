using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell goes on with another action on itself, at the rank of the spell, once at least one creature has the result, as one that feeds on the life it took.
    public sealed class SpellActionOnUserAfterResultEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action On User After Result";

        private string _When = "Success|Failure";
        private string _TraitPaths = "";
        private string _ActionPath = "";

        public SpellActionOnUserAfterResultEffect()
            : base(Name, false)
        {
        }

        public SpellActionOnUserAfterResultEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _TraitPaths = BR.ReadString();
            _ActionPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_TraitPaths);
            BW.Write(_ActionPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellUserResultActionFollowUp(_When, _TraitPaths, _ActionPath));
            return "Goes on with an action on its user after a result";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionOnUserAfterResultEffect NewEffect = new SpellActionOnUserAfterResultEffect(Params);
            NewEffect._When = _When;
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionOnUserAfterResultEffect CopyEffect = (SpellActionOnUserAfterResultEffect)Copy;
            _When = CopyEffect._When;
            _TraitPaths = CopyEffect._TraitPaths;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Follow Up")]
        [Description("The results of the save or of the Strike it needs: Hit, Critical, Success, Failure, FailureOnly, CriticalFailure or Always, or several of them separated by |. Success and Failure for any result on which a basic save lets damage through.")]
        [DefaultValue("Success|Failure")]
        public string When
        {
            get
            {
                return _When;
            }

            set
            {
                _When = value;
            }
        }

        [Category("Follow Up")]
        [Description("Paths of the traits the creature needs one of, relative to Life Sim/Traits, separated by |. Empty for any creature.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Follow Up")]
        [Description("The action used, a spell of type Action, relative to Life Sim/Spells, without the file extension.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }

            set
            {
                _ActionPath = value;
            }
        }

        #endregion
    }
}
