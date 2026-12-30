using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The character spends hours to spread a rumor that makes the town listen to its household, or that turns against it.
    /// </summary>
    public sealed class SowRumorEffect : ActionEffect
    {
        public const string SowRumorEffectName = "Sow Rumor";

        private double _TalkHours = 2d;
        private int _Difficulty = 20;
        private string _NeededFeat = string.Empty;

        public SowRumorEffect()
            : base(SowRumorEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_TalkHours);
            BW.Write(_Difficulty);
            BW.Write(_NeededFeat);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            SowRumorEffect LoadedEffect = new SowRumorEffect();
            LoadedEffect._TalkHours = BR.ReadDouble();
            LoadedEffect._Difficulty = BR.ReadInt32();
            LoadedEffect._NeededFeat = BR.ReadString();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        // One rumor at a time.
        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Talker = Params.Owner;
            int Town = TownLife.GetTownAround(Talker);
            return (_NeededFeat.Length == 0 || Talker.HasFeat(_NeededFeat)) && Talker.TimedActivity.CanBegin() && Town >= 0 && TownLife.Book.Towns[Town].Law.RumorBonus == 0;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            Params.Owner.TimedActivity.Begin(new SowRumorActivity(_TalkHours, _Difficulty));
        }

        public override void ActivateAutomatedAction()
        {
        }

        #region Properties

        [Category("Rumor")]
        [Description("How many hours of the world it takes.")]
        [DefaultValue(2d)]
        public double TalkHours
        {
            get
            {
                return _TalkHours;
            }

            set
            {
                _TalkHours = value;
            }
        }

        [Category("Rumor")]
        [Description("The DC of the Deception check.")]
        [DefaultValue(20)]
        public int Difficulty
        {
            get
            {
                return _Difficulty;
            }

            set
            {
                _Difficulty = value;
            }
        }

        [Category("Rumor")]
        [Description("The path of the feat the character must have, under Life Sim/Feats. Empty for an action everyone has.")]
        [DefaultValue("")]
        public string NeededFeat
        {
            get
            {
                return _NeededFeat;
            }

            set
            {
                _NeededFeat = value;
            }
        }

        #endregion
    }
}
