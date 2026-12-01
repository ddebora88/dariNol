using System;
using System.Globalization;

namespace DariNol.Core
{
    /// <summary>
    /// Event musiman mengikuti kalender Hijriah, jadi tanggalnya bergeser sekitar 11 hari tiap tahun.
    /// Memakai UmAlQuraCalendar bawaan .NET, sehingga tidak perlu tabel tanggal yang dirawat manual.
    ///
    /// Catatan akurasi: pemerintah Indonesia menetapkan awal Ramadan dan Idul Fitri lewat sidang isbat,
    /// dan hasilnya bisa berbeda satu hari dari kalender Umm al-Qura. Selisih satu hari dianggap wajar
    /// untuk sebuah event dalam game.
    /// </summary>
    public static class SeasonCalendar
    {
        public const int RamadanMonth = 9;
        public const int SyawalMonth = 10;
        /// <summary>Lebaran dirayakan selama 7 hari pertama Syawal.</summary>
        public const int LebaranDays = 7;

        static readonly UmAlQuraCalendar Cal = new UmAlQuraCalendar();

        public struct Hijri
        {
            public int Year, Month, Day;
        }

        /// <summary>Mengembalikan false jika tanggal di luar rentang kalender (1900–2077 M).</summary>
        public static bool TryHijri(DateTime d, out Hijri h)
        {
            h = default(Hijri);
            try
            {
                h.Year = Cal.GetYear(d);
                h.Month = Cal.GetMonth(d);
                h.Day = Cal.GetDayOfMonth(d);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        public static Season SeasonAt(DateTime d)
        {
            Hijri h;
            if (!TryHijri(d, out h)) return Season.None;
            if (h.Month == RamadanMonth) return Season.Ramadan;
            if (h.Month == SyawalMonth && h.Day <= LebaranDays) return Season.Lebaran;
            return Season.None;
        }

        /// <summary>Kunci progres per tahun Hijriah, mis. "ramadan-1448".</summary>
        public static string Key(Season s, DateTime d)
        {
            Hijri h;
            string year = TryHijri(d, out h) ? h.Year.ToString() : "x";
            return SeasonName(s) + "-" + year;
        }

        public static string SeasonName(Season s)
        {
            return s == Season.Ramadan ? "ramadan" : s == Season.Lebaran ? "lebaran" : "none";
        }
    }
}
