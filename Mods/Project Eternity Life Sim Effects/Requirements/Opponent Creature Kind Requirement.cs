using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the opponent is of one of these kinds of creatures, by the name of their entries in the bestiary, or of a kind its hunter chose.
    public sealed class OpponentCreatureKindRequirement : LifeSimRequirement
    {
        private string _Names = "";
        private string _TraitFolder = "";

        public OpponentCreatureKindRequirement()
            : this(null)
        {
        }

        public OpponentCreatureKindRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Creature Kind", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Names = BR.ReadString();
            _TraitFolder = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Names);
            BW.Write(_TraitFolder);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            BestiaryEntry Kind = Params.BattleContext.Opponent.Combat.Creature;
            if (Kind == null)
            {
                return false;
            }

            if (_TraitFolder.Length > 0 && Params.BattleContext.Self.HasCreatureTrait(_TraitFolder + "/" + Kind.Name))
            {
                return true;
            }

            string[] ArrayName = _Names.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            return Array.IndexOf(ArrayName, Kind.Name) >= 0;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentCreatureKindRequirement NewRequirement = new OpponentCreatureKindRequirement(Params);
            NewRequirement._Names = _Names;
            NewRequirement._TraitFolder = _TraitFolder;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentCreatureKindRequirement CopyRequirement = (OpponentCreatureKindRequirement)Copy;
            _Names = CopyRequirement._Names;
            _TraitFolder = CopyRequirement._TraitFolder;
        }

        #region Properties

        [Category("Creature")]
        [Description("The names of the kinds, separated by |, such as Succubus|Balor. Empty for the chosen ones only.")]
        [DefaultValue("")]
        public string Names
        {
            get
            {
                return _Names;
            }

            set
            {
                _Names = value;
            }
        }

        [Category("Creature")]
        [Description("The folder of the traits the character chose its kinds with, each named after a kind. Empty for none.")]
        [DefaultValue("")]
        public string TraitFolder
        {
            get
            {
                return _TraitFolder;
            }

            set
            {
                _TraitFolder = value;
            }
        }

        #endregion
    }
}
