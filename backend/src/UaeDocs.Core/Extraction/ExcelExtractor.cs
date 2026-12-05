using ClosedXML.Excel;

namespace UaeDocs.Core.Extraction;

public static class ExcelExtractor
{
    public static string Extract(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var wb = new XLWorkbook(stream);
        var sb = new System.Text.StringBuilder();
        foreach (var ws in wb.Worksheets)
        {
            sb.AppendLine($"### Sheet: {ws.Name}");
            foreach (var row in ws.RowsUsed())
            {
                var cells = row.CellsUsed().Select(c => c.GetValue<string>());
                sb.AppendLine(string.Join(" | ", cells));
            }
        }
        return sb.ToString();
    }
}
