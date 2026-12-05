namespace UaeDocs.Core.Prompts;

public static class GenericPrompt
{
    public const string SystemPrompt ="You extract structured JSON from documents. Output valid JSON only. Never add markdown fences.";

    public static string BuildUserPrompt(string rawText) => $$"""
Extract structured information from the following document. Return ONE JSON object.

Required keys (use null if not found):
- "documentType": e.g. invoice, contract, letter, receipt, id, report, other
- "title": short title
- "date": ISO 8601 (YYYY-MM-DD) if a date is present, else null
- "language": "en" | "ar" | "mixed"
- "parties": array of names (people or companies), or []
- "amounts": array of objects {"value": number, "currency": "AED", "context": "total|subtotal|tax|other"}, or []
- "referenceNumber": invoice/contract/ref number, or null
- "summary": one sentence describing the document

Document text:
---
{{rawText}}
---

Return ONLY the JSON object. No other text.
""";
}
