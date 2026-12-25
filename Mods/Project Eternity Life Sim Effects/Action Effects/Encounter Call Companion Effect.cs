using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Calls the user's companion in a fight: it appears beside the user, and can act at once. When it was there already, it goes away instead.
    public sealed class EncounterCallCompanionEffect : ActionEffect
    {
        private string _CompanionClassPath = "";
        private int _ArrivalActions = 1;
        private string _ArrivalActionPath = "";

        public EncounterCallCompanionEffect()
            : base("Encounter Call Companion")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;

            return Encounter != null && Encounter.CanCallCompanion(Params.Owner, Capability, _CompanionClassPath);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            CallCompanion(Capability);
        }

        public override void ActivateAutomatedAction()
        {
            CallCompanion(Params.ActivationContext.ActivatedAction);
        }

        public override bool PreviewForAI()
        {
            return CanActivate(Params.ActivationContext.ActivatedAction);
        }

        private void CallCompanion(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter == null)
            {
                Params.Owner.Logs.AddLog("The companion is only called in an encounter.");
                return;
            }

            Encounter.CallCompanion(Params.Owner, Capability, _CompanionClassPath, _ArrivalActions, _ArrivalActionPath);
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_CompanionClassPath);
            BW.Write(_ArrivalActions);
            BW.Write(_ArrivalActionPath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            EncounterCallCompanionEffect NewEffect = new EncounterCallCompanionEffect();
            NewEffect._CompanionClassPath = BR.ReadString();
            NewEffect._ArrivalActions = BR.ReadInt32();
            NewEffect._ArrivalActionPath = BR.ReadString();
            return NewEffect;
        }

        #region Properties

        [Category("Companion")]
        [Description("Class of the companion that is called, relative to Life Sim/Classes, without the file extension.")]
        [DefaultValue("")]
        public string CompanionClassPath
        {
            get
            {
                return _CompanionClassPath;
            }

            set
            {
                _CompanionClassPath = value;
            }
        }

        [Category("Companion")]
        [Description("Actions the companion can use at once as it appears.")]
        [DefaultValue(1)]
        public int ArrivalActions
        {
            get
            {
                return _ArrivalActions;
            }

            set
            {
                _ArrivalActions = value;
            }
        }

        [Category("Companion")]
        [Description("Path of an action of the companion under Life Sim/Spells that happens as it appears, as an explosion. Empty for none.")]
        [DefaultValue("")]
        public string ArrivalActionPath
        {
            get
            {
                return _ArrivalActionPath;
            }

            set
            {
                _ArrivalActionPath = value;
            }
        }

        #endregion
    }
}
