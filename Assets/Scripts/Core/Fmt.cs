using System;
using System.Globalization;
using System.Text;

namespace DariNol.Core
{
    /// <summary>Pemformat angka gaya Indonesia. Dibuat manual supaya tidak bergantung pada data budaya perangkat.</summary>
    public static class Fmt
    {
        static string Group(long n)
        {
            string s = Math.Abs(n).ToString(CultureInfo.InvariantCulture);
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && (s.Length - i) % 3 == 0) sb.Append('.');
                sb.Append(s[i]);
            }
            return (n < 0 ? "-" : "") + sb;
        }

        /// <summary>Satu desimal dengan koma, tanpa nol di belakang: 1,5 / 25 / 1.250.</summary>
        static string Dec1(double v)
        {
            double r = Math.Floor(v * 10 + 0.5) / 10;
            long ip = (long)Math.Floor(r);
            int frac = (int)Math.Floor((r - ip) * 10 + 0.5);
            if (frac >= 10) { ip++; frac = 0; }
            return frac == 0 ? Group(ip) : Group(ip) + "," + frac;
        }

        /// <summary>Rupiah ringkas: Rp 1.500, Rp 25 rb, Rp 1,5 jt, Rp 2,3 M.</summary>
        public static string Rp(double n)
        {
            long v = (long)Math.Floor(n);
            if (v < 10000) return "Rp " + Group(v);
            if (v < 1000000) return "Rp " + Dec1(v / 1000.0) + " rb";
            if (v < 1000000000) return "Rp " + Dec1(v / 1000000.0) + " jt";
            return "Rp " + Dec1(v / 1000000000.0) + " M";
        }

        public static string Duration(double seconds)
        {
            int h = (int)Math.Floor(seconds / 3600);
            int m = (int)Math.Floor((seconds % 3600) / 60);
            if (h > 0) return m > 0 ? h + " jam " + m + " menit" : h + " jam";
            return Math.Max(1, m) + " menit";
        }

        /// <summary>Menit:detik, mis. 1:05.</summary>
        public static string MinSec(double seconds)
        {
            int t = (int)Math.Ceiling(Math.Max(0, seconds));
            return (t / 60) + ":" + (t % 60).ToString("00");
        }
    }
}
