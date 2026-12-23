using System.Text.Json.Serialization;

namespace _2026_WpfApp6
{
    public class AQIdata
    {
        public string sitename { get; set; } = string.Empty;
        public string county { get; set; } = string.Empty;
        public string aqi { get; set; } = string.Empty;
        public string pollutant { get; set; } = string.Empty;
        public string status { get; set; } = string.Empty;
        public string so2 { get; set; } = string.Empty;
        public string co { get; set; } = string.Empty;
        public string o3 { get; set; } = string.Empty;
        public string o3_8hr { get; set; } = string.Empty;
        public string pm10 { get; set; } = string.Empty;

        [JsonPropertyName("pm2.5")]
        public string pm25 { get; set; } = string.Empty;

        public string no2 { get; set; } = string.Empty;
        public string nox { get; set; } = string.Empty;
        public string no { get; set; } = string.Empty;
        public string wind_speed { get; set; } = string.Empty;
        public string wind_direc { get; set; } = string.Empty;
        public string publishtime { get; set; } = string.Empty;
        public string co_8hr { get; set; } = string.Empty;

        [JsonPropertyName("pm2.5_avg")]
        public string pm25_avg { get; set; } = string.Empty;

        public string pm10_avg { get; set; } = string.Empty;
        public string so2_avg { get; set; } = string.Empty;
        public string longitude { get; set; } = string.Empty;
        public string latitude { get; set; } = string.Empty;
        public string siteid { get; set; } = string.Empty;

        /// <summary>
        /// 依據欄位名稱安全取得數值（若為空字串或 "-" 則回傳 0）
        /// </summary>
        public double GetNumericValue(string fieldName)
        {
            string? raw = fieldName switch
            {
                "aqi" => aqi,
                "so2" => so2,
                "co" => co,
                "o3" => o3,
                "o3_8hr" => o3_8hr,
                "pm10" => pm10,
                "pm25" => pm25,
                "no2" => no2,
                "nox" => nox,
                "no" => no,
                "wind_speed" => wind_speed,
                "wind_direc" => wind_direc,
                "co_8hr" => co_8hr,
                "pm25_avg" => pm25_avg,
                "pm10_avg" => pm10_avg,
                "so2_avg" => so2_avg,
                _ => null
            };

            return double.TryParse(raw, out double value) ? value : 0;
        }
    }
}
