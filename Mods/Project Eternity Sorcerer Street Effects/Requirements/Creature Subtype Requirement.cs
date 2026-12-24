using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCreatureSubtypeRequirement : SorcererStreetRequirement
    {
        public enum Targets { Self, Opponent }

        private Targets _Target;
        private string[] _ArrayRequiredSubtype;

        public SorcererStreetCreatureSubtypeRequirement()
            : this(null)
        {
        }

        public SorcererStreetCreatureSubtypeRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Creature Subtype", Params)
        {
            _Target = Targets.Opponent;
            _ArrayRequiredSubtype = Array.Empty<string>();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_ArrayRequiredSubtype.Length);
            foreach (string RequiredSubtype in _ArrayRequiredSubtype)
            {
                BW.Write(RequiredSubtype);
            }
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            int SubtypeCount = BR.ReadByte();
            _ArrayRequiredSubtype = new string[SubtypeCount];
            for (int S = 0; S < SubtypeCount; S++)
            {
                _ArrayRequiredSubtype[S] = BR.ReadString();
            }
        }

        public override bool CanActivatePassive()
        {
            BattleCreatureInfo TargetCreature = Params.GlobalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = Params.GlobalContext.OpponentCreature;
            }

            if (TargetCreature.Creature == null)
            {
                return false;
            }

            return Array.IndexOf(_ArrayRequiredSubtype, TargetCreature.Creature.GetCurrentSubtype(Params.GlobalContext.EffectActivationPhase)) >= 0;
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetCreatureSubtypeRequirement NewRequirement = new SorcererStreetCreatureSubtypeRequirement(Params);

            NewRequirement._Target = _Target;
            NewRequirement._ArrayRequiredSubtype = _ArrayRequiredSubtype;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetCreatureSubtypeRequirement CopyRequirement = (SorcererStreetCreatureSubtypeRequirement)Copy;

            _Target = CopyRequirement._Target;
            _ArrayRequiredSubtype = CopyRequirement._ArrayRequiredSubtype;
        }

        #region Properties

        [Category("Effects"),
        Description("The creature whose subtype is checked."),
        DefaultValue(Targets.Opponent)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Effects"),
        Description("The creature must have one of these subtypes, written as in the creature card editor: Humanoid, Animal, Dragon, Plant or Spirit.")]
        public string[] RequiredSubtypes
        {
            get
            {
                return _ArrayRequiredSubtype;
            }
            set
            {
                _ArrayRequiredSubtype = value;
            }
        }

        #endregion
    }
}
