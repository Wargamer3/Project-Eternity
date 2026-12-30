using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Who lives in the town, what they do and when.
    /// </summary>
    public sealed class ResidentsInformationEffect : InformationEffect
    {
        public const string ResidentsInformationEffectName = "Residents Information";

        private int _Count = 4;

        public ResidentsInformationEffect()
            : base(ResidentsInformationEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            base.DoWrite(BW);
            BW.Write(_Count);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            ResidentsInformationEffect LoadedEffect = new ResidentsInformationEffect();
            LoadedEffect.ReadFavor(BR);
            LoadedEffect._Count = BR.ReadInt32();
            return LoadedEffect;
        }

        // A false answer gives each one the work of another.
        public override List<string> GetNews(PlayerCharacter Asker, int Town, bool IsTrue)
        {
            List<TownPerson> ListResident = TownLife.Book.Group(Town);
            List<string> ListNews = new List<string>();
            double Hour = WorkSchedule.GetHour(Asker);
            while (ListResident.Count > 0 && ListNews.Count < _Count)
            {
                TownPerson Resident = ListResident[RandomHelper.Next(ListResident.Count)];
                ListResident.Remove(Resident);
                TownPerson Worker = Resident;
                if (!IsTrue && ListResident.Count > 0)
                {
                    Worker = ListResident[RandomHelper.Next(ListResident.Count)];
                }

                ListNews.Add(Resident.Name + ": " + WorkSchedule.GetDutyLabel(Worker, Hour) + ".");
            }

            return ListNews;
        }

        #region Properties

        [Category("Information")]
        [Description("How many residents the asker hears about.")]
        [DefaultValue(4)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        #endregion
    }
}
