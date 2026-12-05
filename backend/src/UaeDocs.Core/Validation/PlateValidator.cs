/*namespace UaeDocs.Core.Validation;

public static class PlateValidator
{
    private static readonly Dictionary<string, (int min, int max)> EmirateDigitRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Abu Dhabi"] = (1, 5),
        ["Dubai"]     = (1, 5),
        ["Sharjah"]   = (1, 5),
        ["Ajman"]     = (1, 5),
        ["RAK"]       = (1, 5),
        ["Fujairah"]  = (1, 5),
        ["UAQ"]       = (1, 5)
    };

    public static (bool ok, List<string> issues) Validate(Dictionary<string, object?> fields)
    {
        var issues = new List<string>();
        var emirate = fields.TryGetValue("emirate", out var e) ? e?.ToString() : null;
        var number = fields.TryGetValue("number", out var n) ? n?.ToString() : null;
        var codeEn = fields.TryGetValue("codeEn", out var c) ? c?.ToString() : null;

        if (string.IsNullOrWhiteSpace(emirate))
            issues.Add("emirate missing");
        else if (!EmirateDigitRules.ContainsKey(emirate))
            issues.Add($"unknown emirate '{emirate}'");

        if (string.IsNullOrWhiteSpace(number))
            issues.Add("number missing");
        else
        {
            if (!number.All(char.IsDigit)) issues.Add("number must be digits only");
            else if (emirate != null && EmirateDigitRules.TryGetValue(emirate, out var r))
            {
                if (number.Length < r.min || number.Length > r.max)
                    issues.Add($"number length {number.Length} out of range for {emirate}");
            }
        }

        if (string.IsNullOrWhiteSpace(codeEn))
            issues.Add("codeEn missing");

        return (issues.Count == 0, issues);
    }
}
*/

namespace UaeDocs.Core.Validation;

public static class PlateValidator
{
    private static readonly Dictionary<string, (int min, int max)> EmirateDigitRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Abu Dhabi"] = (1, 5),
        ["Dubai"] = (1, 5),
        ["Sharjah"] = (1, 5),
        ["Ajman"] = (1, 5),
        ["RAK"] = (1, 5),
        ["Fujairah"] = (1, 5),
        ["UAQ"] = (1, 5)
    };

    private static readonly HashSet<string> ValidArabicTypes = new(StringComparer.Ordinal)
    {
        "خصوصي", "عمومي", "نقل عام", "نقل خاص", "تجاري",
        "أجرة", "تصدير", "تحت التجربة", "مؤقت", "حكومي",
        "هيئة دبلوماسية", "دراجة نارية"
    };

    public static (bool ok, List<string> issues) Validate(Dictionary<string, object?> fields)
    {
        var issues = new List<string>();
        var emirate = GetStr(fields, "emirate");
        var number = GetStr(fields, "number");
        var codeEn = GetStr(fields, "codeEn");
        var plateCategory = GetStr(fields, "plateCategory");
        var plateTypeAr = GetStr(fields, "plateTypeAr");

        if (string.IsNullOrWhiteSpace(emirate))
        {
            issues.Add("emirate missing");
        }
        else if (!EmirateDigitRules.ContainsKey(emirate))
        {
            issues.Add($"unknown emirate '{emirate}'");
        }

        if (string.IsNullOrWhiteSpace(number))
        {
            issues.Add("number missing");
        }
        else if (!number.All(char.IsDigit))
        {
            issues.Add("number must be digits only");
        }
        else if (emirate != null && EmirateDigitRules.TryGetValue(emirate, out var r))
        {
            if (number.Length < r.min || number.Length > r.max)
                issues.Add($"number length {number.Length} out of range for {emirate}");
        }

        // Sharjah legacy plates & government/diplomatic plates often have no letter/category code
        bool codeOptional = string.Equals(emirate, "Sharjah", StringComparison.OrdinalIgnoreCase)
            || plateCategory is "government" or "export_or_diplomatic";

        if (string.IsNullOrWhiteSpace(codeEn) && !codeOptional)
        {
            issues.Add("codeEn missing");
        }

        if (!string.IsNullOrWhiteSpace(plateTypeAr) && !ValidArabicTypes.Contains(plateTypeAr))
        {
            issues.Add($"unrecognized Arabic plateTypeAr '{plateTypeAr}'");
        }

        return (issues.Count == 0, issues);
    }

    private static string? GetStr(Dictionary<string, object?> fields, string key) =>
        fields.TryGetValue(key, out var val) ? val?.ToString()?.Trim() : null;
}
