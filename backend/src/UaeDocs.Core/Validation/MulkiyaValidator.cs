using System.Text.RegularExpressions;

namespace UaeDocs.Core.Validation;

public static class MulkiyaValidator
{
    public static (bool ok, List<string> issues) Validate(Dictionary<string, object?> fields)
    {
        var issues = new List<string>();
        var side = GetStr(fields, "documentSide");
        var plateNumber = GetStr(fields, "plateNumber");
        var tcNo = GetStr(fields, "tcNo");
        var expDate = GetStr(fields, "expDate");
        var chassisNo = GetStr(fields, "chassisNo");

        // Front-side checks (if not explicitly back-only)
        if (!string.Equals(side, "back", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(plateNumber))
                issues.Add("plateNumber missing");

            if (string.IsNullOrWhiteSpace(tcNo))
                issues.Add("tcNo (Traffic Code No.) missing");
            else if (!tcNo.All(char.IsDigit))
                issues.Add("tcNo must be digits only");

            if (!string.IsNullOrWhiteSpace(expDate) && !Regex.IsMatch(expDate, @"^\d{4}-\d{2}-\d{2}$"))
                issues.Add($"expDate '{expDate}' is not normalized to YYYY-MM-DD");
        }

        // Back-side checks (if chassisNo is present)
        if (!string.IsNullOrWhiteSpace(chassisNo) && chassisNo.Length != 17)
        {
            issues.Add($"chassisNo length is {chassisNo.Length} (expected 17-character VIN)");
        }

        return (issues.Count == 0, issues);
    }

    private static string? GetStr(Dictionary<string, object?> fields, string key) =>
        fields.TryGetValue(key, out var val) ? val?.ToString()?.Trim() : null;
}
