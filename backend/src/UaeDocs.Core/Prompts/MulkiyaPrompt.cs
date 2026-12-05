namespace UaeDocs.Core.Prompts;

public static class MulkiyaPrompt
{
    public const string SystemPrompt =
        "You are an expert bilingual (Arabic/English) UAE government document parser specializing in UAE Vehicle Licenses (Mulkiya / رخصة مركبة). " +
        "Your ONLY output must be a single, valid JSON object. " +
        "Do NOT output markdown blocks (```json), explanations, or commentary. " +
        "STRICT RULE: Extract ONLY what is actually printed in the attached image or text. Never guess, default to Dubai, copy placeholder text, or repeat words; use null for any blank, missing, or illegible field.";

    public const string UserPrompt = """
Extract all vehicle registration details from the attached UAE Vehicle License (Mulkiya / رخصة مركبة) image.
Read BOTH the left-hand English fields AND the right-hand Arabic fields carefully.
Note: If the card is rotated sideways, read the text according to its natural orientation.

### FIELD MAPPING & NORMALIZATION RULES

1. **Emirate / Place of Issue (`placeOfIssue`)**:
   - **CRITICAL**: Always check the right-hand Arabic box labeled `جهة الترخيص` FIRST (on Sharjah and Northern Emirates cards, the left-hand English `Place of Issue` box is completely blank!).
   - Also note: Traffic Code (`T. C. No.`) starting with `3` belongs to Sharjah.
   - Map strictly to one of these exact strings:
     - `الشارقة` / Sharjah -> "Sharjah"
     - `دبي` / Dubai -> "Dubai"
     - `أبوظبي` / `أبوظبى` / Abu Dhabi -> "Abu Dhabi"
     - `عجمان` / Ajman -> "Ajman"
     - `رأس الخيمة` / Ras Al Khaimah -> "RAK"
     - `الفجيرة` / Fujairah -> "Fujairah"
     - `أم القيوين` / Umm Al Quwain -> "UAQ"

2. **Traffic Plate Number (`plateCode`, `plateNumber`, `fullPlate`)**:
   - Located in the top center box (`Traffic Plate No. / رقم اللوحة`), e.g., `4 / 81938` -> `plateCode`: "4", `plateNumber`: "81938", `fullPlate`: "4/81938".
   - Convert any Eastern Arabic numerals (٠-٩) to English digits (0-9).

3. **Plate Category / Classification (`plateCategory`, `plateType`, `plateTypeAr`)**:
   - Read the right-hand Arabic box labeled `صنف اللوحة` carefully (do NOT guess "commercial" if it says `خصوصي`):
     - `خصوصي` -> `plateCategory`: "private", `plateType`: "Khusoosi (Private)", `plateTypeAr`: "خصوصي"
     - `عمومي` -> `plateCategory`: "commercial", `plateType`: "Amoomi (Public/Commercial)", `plateTypeAr`: "عمومي"
     - `نقل عام` -> `plateCategory`: "commercial", `plateType`: "Naql Aam (Public Transport/Cargo)", `plateTypeAr`: "نقل عام"
     - `نقل خاص` -> `plateCategory`: "commercial", `plateType`: "Naql Khas (Private Transport)", `plateTypeAr`: "نقل خاص"
     - `تجاري` -> `plateCategory`: "trade_or_temporary", `plateType`: "Tijari (Commercial/Trade)", `plateTypeAr`: "تجاري"
     - `أجرة` -> `plateCategory`: "taxi", `plateType`: "Ojrah (Taxi)", `plateTypeAr`: "أجرة"
     - `تأجير` -> `plateCategory`: "commercial", `plateType`: "Tajeer (Rental/Lease)", `plateTypeAr`: "تأجير"
     - `تصدير` -> `plateCategory`: "export_or_diplomatic", `plateType`: "Tasdeer (Export)", `plateTypeAr`: "تصدير"
     - `حكومي` -> `plateCategory`: "government", `plateType`: "Hukoomi (Government)", `plateTypeAr`: "حكومي"
     - `دراجة نارية` -> `plateCategory`: "motorcycle", `plateType`: "Darrajah Nariyah (Motorcycle)", `plateTypeAr`: "دراجة نارية"

4. **Traffic Code Number (`tcNo`)**:
   - Located in `T. C. No. / الرمز المروري`. Read every single digit carefully from left to right (typically 8 to 10 digits, e.g. `3230019766` — do not drop the leading digit!).

5. **Owner & Nationality (`ownerNameEn`, `ownerNameAr`, `nationality`)**:
   - `Owner`: Extract the English name on the left into `ownerNameEn`.
   - `المالك`: Look directly to the left of the Arabic label `المالك` on the right side of the card and transcribe the Arabic owner name into `ownerNameAr` (set to null ONLY if that box is genuinely blank).
   - `Nationality / الجنسية`: Extract the English nationality (e.g., "PAKISTAN", "UAE", "INDIA").

6. **Dates (`regDate`, `expDate`, `insExpDate`)**:
   - Normalize all dates to `YYYY-MM-DD` format:
     - `Reg. Date / تاريخ الترخيص` -> `regDate`
     - `Exp. Date / إنتهاء الترخيص` -> `expDate`
     - `Ins. Exp. / انتهاء التأمين` -> `insExpDate`

7. **Insurance, Mortgage & Remarks (`insuredBy`, `insuranceType`, `policyNo`, `mortgageBy`, `remarks`)**:
   - `Insured By / مؤمنة لدى`: Read the insurer name printed next to `مؤمنة لدى` (e.g., `دار التأمين ش م ع`). Do NOT put "UNITED ARAB EMIRATES" here.
   - `Insurance Type / نوع التأمين`: Normalize `ضد الغير` -> "Third Party (ضد الغير)", `شامل` -> "Comprehensive (شامل)".
   - `Policy No. / رقم الوثيقة`: Exact alphanumeric string.
   - `Mortgage By / جهة الرهن`: Bank/finance company name, or null if blank.
   - `Remarks / ملاحظات`: Exact notes text if present, or null if blank. NEVER repeat the label word `ملاحظات`.

8. **Back-of-Card Vehicle Specs (Populate ONLY if the back side is shown, otherwise null)**:
   - `chassisNo` (`رقم القاعدة` / VIN - 17 characters)
   - `engineNo` (`رقم المحرك`)
   - `vehicleMakeModel` (`نوع المركبة` / Make & Model)
   - `modelYear` (`سنة الصنع` / 4-digit year)
   - `vehicleColor` (`اللون`)
   - `vehicleType` (`شكل المركبة` / Body type e.g., Pickup, Bus, Truck, Saloon)
   - `emptyWeight` (`الوزن فارغة`)
   - `grossWeight` (`الوزن الإجمالي`)
   - `passengers` (`عدد الركاب` / integer)
   - `originCountry` (`بلد الصنع`)

### OUTPUT FORMAT
Return ONLY valid JSON with these exact keys (use null if blank or not visible):
{
  "documentSide": null,
  "placeOfIssue": null,
  "plateCode": null,
  "plateNumber": null,
  "fullPlate": null,
  "plateCategory": null,
  "plateType": null,
  "plateTypeAr": null,
  "tcNo": null,
  "ownerNameEn": null,
  "ownerNameAr": null,
  "nationality": null,
  "regDate": null,
  "expDate": null,
  "insuredBy": null,
  "insExpDate": null,
  "insuranceType": null,
  "policyNo": null,
  "mortgageBy": null,
  "remarks": null,
  "chassisNo": null,
  "engineNo": null,
  "vehicleMakeModel": null,
  "modelYear": null,
  "vehicleColor": null,
  "vehicleType": null,
  "emptyWeight": null,
  "grossWeight": null,
  "passengers": null,
  "originCountry": null
}
""";

    public static string BuildFromText(string extractedText) => $$"""
You are given raw OCR or PDF text extracted from a UAE Vehicle License (Mulkiya / رخصة مركبة).
Map the text accurately into the exact JSON schema below.

### KEY ARABIC LABELS TO MATCH IN TEXT
- رقم اللوحة / Traffic Plate No. -> `plateCode`, `plateNumber`, `fullPlate`
- جهة الترخيص / Place of Issue -> `placeOfIssue`: map الشارقة="Sharjah", دبي="Dubai", أبوظبي="Abu Dhabi", عجمان="Ajman", رأس الخيمة="RAK", الفجيرة="Fujairah", أم القيوين="UAQ" (do NOT default to Dubai if الشارقة or a 3-prefixed TC number is present)
- صنف اللوحة / Plate Category -> map خصوصي (Khusoosi), عمومي (Amoomi), نقل عام (Naql Aam), نقل خاص (Naql Khas), تجاري (Tijari), أجرة (Ojrah), تأجير (Tajeer), تصدير (Tasdeer), حكومي (Hukoomi), دراجة نارية (Motorcycle)
- الرمز المروري / T. C. No. -> `tcNo` (all digits, 8–10 digits)
- المالك / Owner -> `ownerNameEn` and/or `ownerNameAr`
- الجنسية / Nationality -> `nationality`
- تاريخ الترخيص / Reg. Date -> `regDate` (YYYY-MM-DD)
- إنتهاء الترخيص / Exp. Date -> `expDate` (YYYY-MM-DD)
- مؤمنة لدى / Insured By -> `insuredBy`
- انتهاء التأمين / Ins. Exp. -> `insExpDate` (YYYY-MM-DD)
- نوع التأمين / Insurance Type -> `insuranceType` ("Third Party (ضد الغير)" or "Comprehensive (شامل)")
- رقم الوثيقة / Policy No. -> `policyNo`
- جهة الرهن / Mortgage By -> `mortgageBy`
- ملاحظات / Remarks -> `remarks` (null if empty; never repeat words)
- رقم القاعدة / Chassis No. -> `chassisNo`
- رقم المحرك / Engine No. -> `engineNo`
- نوع المركبة / Make & Model -> `vehicleMakeModel`
- سنة الصنع / Model Year -> `modelYear`
- اللون / Color -> `vehicleColor`
- شكل المركبة / Vehicle Type -> `vehicleType`
- الوزن فارغة / Empty Weight -> `emptyWeight`
- الوزن الإجمالي / Gross Weight -> `grossWeight`
- عدد الركاب / Passengers -> `passengers`
- بلد الصنع / Origin -> `originCountry`

Convert all Arabic digits (٠-٩) to English digits (0-9). Use null for missing fields. Never invent data.

### OUTPUT FORMAT
Return ONLY valid JSON matching this exact schema (replace null with extracted values; keep null if not found):
{
  "documentSide": null,
  "placeOfIssue": null,
  "plateCode": null,
  "plateNumber": null,
  "fullPlate": null,
  "plateCategory": null,
  "plateType": null,
  "plateTypeAr": null,
  "tcNo": null,
  "ownerNameEn": null,
  "ownerNameAr": null,
  "nationality": null,
  "regDate": null,
  "expDate": null,
  "insuredBy": null,
  "insExpDate": null,
  "insuranceType": null,
  "policyNo": null,
  "mortgageBy": null,
  "remarks": null,
  "chassisNo": null,
  "engineNo": null,
  "vehicleMakeModel": null,
  "modelYear": null,
  "vehicleColor": null,
  "vehicleType": null,
  "emptyWeight": null,
  "grossWeight": null,
  "passengers": null,
  "originCountry": null
}

DOCUMENT TEXT TO PARSE:
---
{{extractedText}}
---
""";
}
