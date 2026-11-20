using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Trait
    {
        public string Name;
        public string Description;
        public List<TraitEffect> ListEffect;

        public Trait()
        {
            Name = string.Empty;
            Description = string.Empty;
            ListEffect = new List<TraitEffect>();
        }

        public Trait(string FilePath)
        {
            FileStream FS = new FileStream("Content/Life Sim/Traits/" + FilePath + ".pet", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            Read(BR);
            BR.Close();
            FS.Close();
        }

        public void Read(BinaryReader BR)
        {
            Name = BR.ReadString();
            Description = BR.ReadString();
            ListEffect = new List<TraitEffect>();
            int ListEffectCount;
            try
            {
                ListEffectCount = BR.ReadByte();
            }
            catch (EndOfStreamException)
            {
                return;
            }


            for (int I = 0; I < ListEffectCount; I++)
            {
                string TraitEffectType = BR.ReadString();
                TraitEffect Prototype;
                if (!TraitEffect.DicEffect.TryGetValue(TraitEffectType, out Prototype))
                {
                    throw new InvalidDataException("Missing trait effect " + TraitEffectType);
                }

                ListEffect.Add(Prototype.LoadCopy(BR));
            }
        }

        public void Write(BinaryWriter BW)
        {
            string Name2 = Name;

            string NameOrDefault;

            if (Name2 != null)
            {
                NameOrDefault = Name2;
            }
            else
            {
                NameOrDefault = string.Empty;
            }

            BW.Write(NameOrDefault);
            string Description2 = Description;

            string DescriptionOrDefault;

            if (Description2 != null)
            {
                DescriptionOrDefault = Description2;
            }
            else
            {
                DescriptionOrDefault = string.Empty;
            }

            BW.Write(DescriptionOrDefault);
            int Count;
            if (ListEffect == null)
            {
                Count = 0;
            }
            else
            {
                Count = ListEffect.Count;
            }
            BW.Write((byte)Count);
            for (int E = 0; E < Count; E++)
            {
                ListEffect[E].Write(BW);
            }
        }
    }
}
