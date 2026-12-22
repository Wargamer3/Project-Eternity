using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How the save file keeps the weapons and the members of the party, whose definitions it only names.
    /// </summary>
    public static class BrightSky2SaveData
    {
        private static void WriteWeapon(BinaryWriter BW, OwnedWeapon SavedWeapon)
        {
            BW.Write(SavedWeapon != null);
            if (SavedWeapon == null)
            {
                return;
            }

            BW.Write(SavedWeapon.Definition.RelativePath);
            BW.Write(SavedWeapon.IsBroken);
            BW.Write(SavedWeapon.Level);
            BW.Write(SavedWeapon.Abs);
            BW.Write(SavedWeapon.WHP);
            BW.Write(SavedWeapon.MaximumWHP);
            BW.Write(SavedWeapon.Attack);
            BW.Write(SavedWeapon.Endurance);
            BW.Write(SavedWeapon.Speed);
            BW.Write(SavedWeapon.Magic);
            BW.Write(SavedWeapon.SynthPoints);
            SavedWeapon.Attributes.Save(BW);
        }

        /// <summary>
        /// Null for an empty hand; a weapon whose file is gone is added to ListLoadError and left out.
        /// </summary>
        private static OwnedWeapon ReadWeapon(BinaryReader BR, List<string> ListLoadError)
        {
            if (!BR.ReadBoolean())
            {
                return null;
            }

            string WeaponPath = BR.ReadString();
            bool IsBroken = BR.ReadBoolean();
            int Level = BR.ReadInt32();
            float Abs = BR.ReadSingle();
            float WHP = BR.ReadSingle();
            int MaximumWHP = BR.ReadInt32();
            int Attack = BR.ReadInt32();
            int Endurance = BR.ReadInt32();
            int Speed = BR.ReadInt32();
            int Magic = BR.ReadInt32();
            int SynthPoints = BR.ReadInt32();
            WeaponAttributes Attributes = new WeaponAttributes(BR);
            string WeaponFilePath = BrightSky2Content.WeaponsPath + WeaponPath + Weapon.FileExtension;
            if (!File.Exists(WeaponFilePath))
            {
                ListLoadError.Add("Missing " + WeaponFilePath);
                return null;
            }

            OwnedWeapon LoadedWeapon = new OwnedWeapon(new Weapon(BrightSky2Content.WeaponsPath, WeaponPath), IsBroken);
            LoadedWeapon.Level = Level;
            LoadedWeapon.Abs = Abs;
            LoadedWeapon.WHP = WHP;
            LoadedWeapon.MaximumWHP = MaximumWHP;
            LoadedWeapon.Attack = Attack;
            LoadedWeapon.Endurance = Endurance;
            LoadedWeapon.Speed = Speed;
            LoadedWeapon.Magic = Magic;
            LoadedWeapon.SynthPoints = SynthPoints;
            LoadedWeapon.Attributes.CopyFrom(Attributes);
            return LoadedWeapon;
        }

        public static void WriteMember(BinaryWriter BW, ActionPartyMember Member)
        {
            BW.Write(Member.HP);
            BW.Write(Member.MaximumHPBonus);
            BW.Write(Member.DefenseBonus);
            Member.Status.Save(BW);
            WriteWeapon(BW, Member.HeldMainWeapon);
            WriteWeapon(BW, Member.HeldSubWeapon);
            WriteWeapon(BW, Member.HeldLegs);
            WriteWeapon(BW, Member.HeldBody);
            BW.Write(Member.ListBagWeapon.Count);
            foreach (OwnedWeapon ActiveWeapon in Member.ListBagWeapon)
            {
                WriteWeapon(BW, ActiveWeapon);
            }
        }

        public static void ReadMember(BinaryReader BR, ActionPartyMember Member, List<string> ListLoadError)
        {
            Member.HP = BR.ReadInt32();
            Member.MaximumHPBonus = BR.ReadInt32();
            Member.DefenseBonus = BR.ReadInt32();
            Member.Status.Load(BR);
            Member.HeldMainWeapon = ReadWeapon(BR, ListLoadError);
            Member.HeldSubWeapon = ReadWeapon(BR, ListLoadError);
            Member.HeldLegs = ReadWeapon(BR, ListLoadError);
            Member.HeldBody = ReadWeapon(BR, ListLoadError);
            Member.ListBagWeapon.Clear();
            int WeaponCount = BR.ReadInt32();
            for (int W = 0; W < WeaponCount; ++W)
            {
                OwnedWeapon LoadedWeapon = ReadWeapon(BR, ListLoadError);
                if (LoadedWeapon != null)
                {
                    Member.ListBagWeapon.Add(LoadedWeapon);
                }
            }
        }

        public static void WritePosition(BinaryWriter BW, Vector3 SavedPosition)
        {
            BW.Write(SavedPosition.X);
            BW.Write(SavedPosition.Y);
            BW.Write(SavedPosition.Z);
        }

        public static Vector3 ReadPosition(BinaryReader BR)
        {
            return new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
        }

        public static void WriteNumbers(BinaryWriter BW, List<int> ListNumber)
        {
            BW.Write(ListNumber.Count);
            foreach (int ActiveNumber in ListNumber)
            {
                BW.Write(ActiveNumber);
            }
        }

        public static void ReadNumbers(BinaryReader BR, List<int> ListNumber)
        {
            ListNumber.Clear();
            int NumberCount = BR.ReadInt32();
            for (int N = 0; N < NumberCount; ++N)
            {
                ListNumber.Add(BR.ReadInt32());
            }
        }

        public static void WriteValues(BinaryWriter BW, Dictionary<int, int> DicValueByNumber)
        {
            BW.Write(DicValueByNumber.Count);
            foreach (KeyValuePair<int, int> ActiveValue in DicValueByNumber)
            {
                BW.Write(ActiveValue.Key);
                BW.Write(ActiveValue.Value);
            }
        }

        public static void ReadValues(BinaryReader BR, Dictionary<int, int> DicValueByNumber)
        {
            DicValueByNumber.Clear();
            int ValueCount = BR.ReadInt32();
            for (int V = 0; V < ValueCount; ++V)
            {
                int Number = BR.ReadInt32();
                DicValueByNumber.Add(Number, BR.ReadInt32());
            }
        }
    }
}
