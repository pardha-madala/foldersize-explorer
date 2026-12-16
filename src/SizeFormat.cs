using System;
using System.Globalization;

namespace FolderSizeExplorer
{
    public static class SizeFormat
    {
        private static readonly string[] Units = { "B", "KB", "MB", "GB", "TB", "PB" };

        public static string Bytes(long bytes)
        {
            if (bytes <= 0) return "0 B";
            if (bytes < 1024) return bytes.ToString("N0", CultureInfo.CurrentCulture) + " B";

            double value = bytes;
            int unit = 0;
            while (value >= 1024.0 && unit < Units.Length - 1)
            {
                value /= 1024.0;
                unit++;
            }

            string format;
            if (value >= 100.0) format = "0";
            else if (value >= 10.0) format = "0.0";
            else format = "0.00";

            return value.ToString(format, CultureInfo.CurrentCulture) + " " + Units[unit];
        }

        public static double Percent(long part, long total)
        {
            if (total <= 0) return 0.0;
            return part * 100.0 / total;
        }

        public static string PercentText(double percent)
        {
            if (percent <= 0.0) return "0%";
            if (percent < 0.01) return "<0.01%";
            if (percent >= 99.95) return "100%";
            if (percent < 1.0) return percent.ToString("0.00", CultureInfo.CurrentCulture) + "%";
            return percent.ToString("0.0", CultureInfo.CurrentCulture) + "%";
        }
    }
}
