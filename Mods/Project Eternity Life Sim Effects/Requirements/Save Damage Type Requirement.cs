using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to a save, valid when the effect saved against deals damage of one of the types, as fire or cold.
    public sealed class SaveDamageTypeRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "Fire";
        private bool _BasicSaveOnly = false;

        public SaveDamageTypeRequirement()
            : this(null)
        {
        }

        public SaveDamageTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Damage Type", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _BasicSaveOnly = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_BasicSaveOnly);
        }

        public override bool CanActivatePassive()
        {
            SaveEffect Effect = Params.SaveContext.Save.Effect;
            if (_BasicSaveOnly && !Effect.HasBasicSave)
            {
                return false;
            }

            foreach (string ListedType in _DamageTypes.Split(','))
            {
                if (Effect.ListDamageType.Contains(ListedType.Trim()))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveDamageTypeRequirement NewRequirement = new SaveDamageTypeRequirement(Params);
            NewRequirement._DamageTypes = _DamageTypes;
            NewRequirement._BasicSaveOnly = _BasicSaveOnly;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveDamageTypeRequirement CopyRequirement = (SaveDamageTypeRequirement)Copy;
            _DamageTypes = CopyRequirement._DamageTypes;
            _BasicSaveOnly = CopyRequirement._BasicSaveOnly;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage types, separated by commas.")]
        [DefaultValue("Fire")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Save")]
        [Description("Only for a basic save.")]
        [DefaultValue(false)]
        public bool BasicSaveOnly
        {
            get
            {
                return _BasicSaveOnly;
            }
            set
            {
                _BasicSaveOnly = value;
            }
        }

        #endregion
    }
}
