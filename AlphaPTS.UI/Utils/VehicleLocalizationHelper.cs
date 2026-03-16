using System;
using System.Collections.Generic;

namespace AlphaPTS.UI.Utils
{
    internal static class VehicleLocalizationHelper
    {
        private static readonly Dictionary<string, string> VehicleTypeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Dahua samples / common
            { "SaloonCar", "Sedan" },
            { "SUV", "SUV" },
            { "MPV", "MPV" },
            { "MicroBus", "Minibüs" },
            { "MicroBüs", "Minibüs" },
            { "MicroTruck", "Kamyonet" },
            { "Truck", "Kamyon" },
            { "Bus", "Otobüs" },
            { "Pickup", "Pick-up" },
            { "Van", "Panelvan" },
            { "Motorcycle", "Motosiklet" },
            { "Bicycle", "Bisiklet" },
            { "Tricycle", "Üç Teker" },
            { "BigTruck", "Tır" },
            { "LargeTruck", "Tır" },
            { "Unknown", "Bilinmiyor" },
        };

        private static readonly Dictionary<string, string> ColorMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "White", "Beyaz" },
            { "Black", "Siyah" },
            { "Gray", "Gri" },
            { "Grey", "Gri" },
            { "Blue", "Mavi" },
            { "Red", "Kırmızı" },
            { "Green", "Yeşil" },
            { "Yellow", "Sarı" },
            { "Orange", "Turuncu" },
            { "Brown", "Kahverengi" },
            { "Purple", "Mor" },
            { "Pink", "Pembe" },
            { "Silver", "Gümüş" },
            { "Gold", "Altın" },
        };

        public static string TranslateVehicleType(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            var trimmed = input.Trim();
            if (VehicleTypeMap.TryGetValue(trimmed, out var tr))
                return tr;

            // Some SDKs can send composite values; translate the first token when possible.
            // Examples: "SaloonCar 0", "SaloonCar/XXX", "SaloonCar-XXX"
            var token = ExtractLeadingToken(trimmed);
            if (string.IsNullOrWhiteSpace(token))
                return trimmed;

            if (!VehicleTypeMap.TryGetValue(token, out var tokenTr))
                return trimmed;

            return tokenTr + trimmed.Substring(token.Length);
        }

        public static string TranslateColor(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            var trimmed = input.Trim();
            if (ColorMap.TryGetValue(trimmed, out var tr))
                return tr;

            var token = ExtractLeadingToken(trimmed);
            if (string.IsNullOrWhiteSpace(token))
                return trimmed;

            if (!ColorMap.TryGetValue(token, out var tokenTr))
                return trimmed;

            return tokenTr + trimmed.Substring(token.Length);
        }

        private static string ExtractLeadingToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            int i = 0;
            while (i < value.Length)
            {
                char ch = value[i];
                if (char.IsLetterOrDigit(ch))
                {
                    i++;
                    continue;
                }

                break;
            }

            return i <= 0 ? value : value.Substring(0, i);
        }
    }
}
