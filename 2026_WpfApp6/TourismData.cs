using System.Globalization;
using System.Text.Json.Serialization;

namespace _2026_WpfApp6
{
    public class TourismData
    {
        [JsonPropertyName("觀光遊憩區別")]
        public string PlaceName { get; set; } = "";

        [JsonPropertyName("遊客人次有門票_需購票")]
        public string PaidVisitors { get; set; } = "";

        [JsonPropertyName("遊客人次無門票_免費")]
        public string FreeVisitors { get; set; } = "";

        [JsonPropertyName("遊客人次假日")]
        public string HolidayVisitors { get; set; } = "";

        [JsonPropertyName("遊客人次非假日")]
        public string WeekdayVisitors { get; set; } = "";

        [JsonPropertyName("門票收入_元")]
        public string TicketIncome { get; set; } = "";

        [JsonPropertyName("上年同月遊客人數")]
        public string LastYearVisitors { get; set; } = "";

        [JsonPropertyName("備註")]
        public string Remark { get; set; } = "";

        [JsonIgnore]
        public bool IsSelected { get; set; }

        [JsonIgnore]
        public double TotalVisitors => GetNumber(PaidVisitors) + GetNumber(FreeVisitors);

        [JsonIgnore]
        public double GrowthRate
        {
            get
            {
                double lastYear = GetNumber(LastYearVisitors);

                if (lastYear <= 0)
                    return 0;

                return (TotalVisitors - lastYear) / lastYear * 100;
            }
        }

        public static double GetNumber(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw == "-")
                return 0;

            return double.TryParse(raw, NumberStyles.Any,
                CultureInfo.InvariantCulture, out double value) ? value : 0;
        }

        public double GetNumericValue(string fieldName)
        {
            return fieldName switch
            {
                "TotalVisitors" => TotalVisitors,
                "PaidVisitors" => GetNumber(PaidVisitors),
                "FreeVisitors" => GetNumber(FreeVisitors),
                "HolidayVisitors" => GetNumber(HolidayVisitors),
                "WeekdayVisitors" => GetNumber(WeekdayVisitors),
                "TicketIncome" => GetNumber(TicketIncome),
                "LastYearVisitors" => GetNumber(LastYearVisitors),
                "GrowthRate" => GrowthRate,
                _ => 0
            };
        }
    }
}