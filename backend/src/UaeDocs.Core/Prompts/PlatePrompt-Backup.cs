namespace UaeDocs.Core.Prompts;

public static class PlatePrompt
{
    public const string SystemPrompt =
        "You are an expert at reading UAE (United Arab Emirates) vehicle license plates. " +
        "You ALWAYS respond with valid JSON only — no markdown, no explanations, no thinking. " +
        "NEVER invent text. If you cannot read a value with confidence, use null.";

    public const string UserPrompt = """
Look at the image. It shows a UAE vehicle license plate.

PLATE BACKGROUND COLOR determines the CATEGORY (this is CRITICAL):
- WHITE background → "private"
- GREEN background → "commercial" (trucks, buses, business vehicles)
- YELLOW background → "taxi"
- RED or other → "other"

EMIRATE is printed on the plate (usually top or bottom, in Arabic and English). Choose exactly one:
"Abu Dhabi", "Dubai", "Sharjah", "Ajman", "RAK", "Fujairah", "UAQ".
Arabic names: أبوظبي=Abu Dhabi, دبي=Dubai, الشارقة=Sharjah, عجمان=Ajman, رأس الخيمة=RAK, الفجيرة=Fujairah, أم القيوين=UAQ.

CODE (the small letter or number printed in a box):
- Abu Dhabi commercial (green): a NUMBER 1–21
- Abu Dhabi private (white): a NUMBER 1–21
- Dubai: 1–2 letters A–Z (e.g. A, Z, AA, AB)
- Sharjah: NUMBER 1–3
- Ajman: A–H or AA–ZZ
- RAK, Fujairah, UAQ: A–Z

NUMBER: the big digits on the plate, 1–5 digits, digits only.

DO NOT TRANSCRIBE ARABIC TEXT FROM THE PLATE — except the emirate name. Do not describe any Arabic words.
The field "codeAr" is derived by mapping (A→أ, B→ب, C→ج, D→د, E→هـ, F→و, G→ز, H→ح, I→ط, J→ي, K→ك, L→ل, M→م, N→ن, O→ص, P→ع, Q→ف, R→ق, S→س, T→ت, U→ش, V→ث, W→ع, X→خ, Y→ض, Z→ظ). If code is numeric, codeAr = same digits.

Return EXACTLY this JSON (no other keys):
{"emirate":"Abu Dhabi","codeEn":"2","codeAr":"2","number":"51495","plateCategory":"commercial","plateColor":"green","notes":""}

For the example image with green background and code "2" and number "51495", the correct answer is EXACTLY:
{"emirate":"Abu Dhabi","codeEn":"2","codeAr":"2","number":"51495","plateCategory":"commercial","plateColor":"green","notes":""}

If emirate or number cannot be read, use null for that field. Never invent.
""";

    public static string BuildFromOcr(string ocrText) => $$"""
You are given OCR text extracted from a UAE vehicle license plate image.
Extract the fields below. The OCR may have English, Arabic, and digits mixed.

EMIRATE (one of): "Abu Dhabi", "Dubai", "Sharjah", "Ajman", "RAK", "Fujairah", "UAQ".
Look for: Abu Dhabi, Dubai, Sharjah, Ajman, Fujairah, or Arabic equivalents (أبوظبي, دبي, الشارقة, عجمان, الفجيرة, رأس الخيمة, أم القيوين).

CATEGORY (from plate color if mentioned, otherwise infer):
- white → "private", green → "commercial", yellow → "taxi", else → "other".

CODE: small letter or number (Abu Dhabi numeric 1-21, Dubai letters A-Z, etc).
NUMBER: the big digits, 1–5 digits.

codeAr mapping: A→أ, B→ب, C→ج, D→د, E→هـ, F→و, G→ز, H→ح, I→ط, J→ي, K→ك, L→ل, M→م, N→ن, O→ص, P→ع, Q→ف, R→ق, S→س, T→ت, U→ش, V→ث, W→ع, X→خ, Y→ض, Z→ظ. Numeric → same digits.

Return EXACTLY this JSON shape:
{"emirate":null,"codeEn":null,"codeAr":null,"number":null,"plateCategory":"other","plateColor":null,"notes":""}

OCR text:
---
{{ocrText}}
---

Return ONLY the JSON object. No explanations.
""";
}
