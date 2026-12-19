using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes the spell detect what is around its user, in its area: the spells that affect the creatures there and the items with the traits they carry.
    // The spell can then be cast outside an encounter, among the people of its user's map. Its user's log tells what it found.
    public sealed class SpellDetectionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Detection";

        private bool _DetectsActiveSpells = true;
        private string _ItemTraitPaths = "";
        private bool _ReportsHighestRank = false;
        private bool _ReportsSources = false;

        public SpellDetectionEffect()
            : base(Name, false)
        {
        }

        public SpellDetectionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DetectsActiveSpells = BR.ReadBoolean();
            _ItemTraitPaths = BR.ReadString();
            _ReportsHighestRank = BR.ReadBoolean();
            _ReportsSources = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DetectsActiveSpells);
            BW.Write(_ItemTraitPaths);
            BW.Write(_ReportsHighestRank);
            BW.Write(_ReportsSources);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellDetection Detection = Params.SpellCastContext.Detection;
            Detection.DetectsActiveSpells |= _DetectsActiveSpells;
            foreach (string ItemTraitPath in _ItemTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Detection.ListItemTraitPath.Contains(ItemTraitPath))
                {
                    Detection.ListItemTraitPath.Add(ItemTraitPath);
                }
            }

            Detection.ReportsHighestRank |= _ReportsHighestRank;
            Detection.ReportsSources |= _ReportsSources;
            return "Detection";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDetectionEffect NewEffect = new SpellDetectionEffect(Params);
            NewEffect._DetectsActiveSpells = _DetectsActiveSpells;
            NewEffect._ItemTraitPaths = _ItemTraitPaths;
            NewEffect._ReportsHighestRank = _ReportsHighestRank;
            NewEffect._ReportsSources = _ReportsSources;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDetectionEffect CopyEffect = (SpellDetectionEffect)Copy;
            _DetectsActiveSpells = CopyEffect._DetectsActiveSpells;
            _ItemTraitPaths = CopyEffect._ItemTraitPaths;
            _ReportsHighestRank = CopyEffect._ReportsHighestRank;
            _ReportsSources = CopyEffect._ReportsSources;
        }

        #region Properties

        [Category("Detection")]
        [Description("True when the spell detects the spells that affect the creatures in its area other than its user, except the spells its user cast.")]
        [DefaultValue(true)]
        public bool DetectsActiveSpells
        {
            get
            {
                return _DetectsActiveSpells;
            }
            set
            {
                _DetectsActiveSpells = value;
            }
        }

        [Category("Detection")]
        [Description("Trait paths, separated by |, of the items the spell detects on the creatures in its area other than its user, such as Pathfinder 2e/Traits/Magical.")]
        [DefaultValue("")]
        public string ItemTraitPaths
        {
            get
            {
                return _ItemTraitPaths;
            }
            set
            {
                _ItemTraitPaths = value;
            }
        }

        [Category("Detection")]
        [Description("True when the spell tells the rank of the strongest spell, or spell held by an item, it detects.")]
        [DefaultValue(false)]
        public bool ReportsHighestRank
        {
            get
            {
                return _ReportsHighestRank;
            }
            set
            {
                _ReportsHighestRank = value;
            }
        }

        [Category("Detection")]
        [Description("True when the spell tells which creatures what it detects comes from.")]
        [DefaultValue(false)]
        public bool ReportsSources
        {
            get
            {
                return _ReportsSources;
            }
            set
            {
                _ReportsSources = value;
            }
        }

        #endregion
    }
}
