using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell makes each creature it reaches take actions for its user, from where that creature stands, as a puppet that strikes the one beside it. Each action is a
    // spell of the spell user. Added at the Spell Cast or the Spell Sustain moment.
    public sealed class SpellActsFromTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Acts From Target";

        private string _ActionPaths = "";

        public SpellActsFromTargetEffect()
            : base(Name, false)
        {
        }

        public SpellActsFromTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            List<string> ListActionPath = new List<string>(_ActionPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Params.SpellCastContext.ListFollowUp.Add(new SpellPuppetFollowUp(ListActionPath));
            return "Acts from the target";
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellActsFromTargetEffect NewEffect = new SpellActsFromTargetEffect(Params);
            NewEffect._ActionPaths = _ActionPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActsFromTargetEffect CopyEffect = (SpellActsFromTargetEffect)Copy;
            _ActionPaths = CopyEffect._ActionPaths;
        }

        #region Properties

        [Category("Actions")]
        [Description("Paths under Content/Life Sim/Spells of these actions, separated by |.")]
        [DefaultValue("")]
        public string ActionPaths
        {
            get
            {
                return _ActionPaths;
            }

            set
            {
                _ActionPaths = value;
            }
        }

        #endregion
    }
}
