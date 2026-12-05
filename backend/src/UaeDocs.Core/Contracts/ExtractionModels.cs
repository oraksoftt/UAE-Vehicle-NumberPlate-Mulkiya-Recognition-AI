using System.Text.Json.Serialization;

namespace UaeDocs.Core.Contracts;

public class ExtractionResult
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string FileName { get; set; } = "";
    public string DocType { get; set; } = "GenericDoc";
    public string Status { get; set; } = "Extracted";
    public bool ReviewRequired { get; set; }
    public double Confidence { get; set; }
    public Dictionary<string, object?> Fields { get; set; } = new();
    public Dictionary<string, double> FieldConfidence { get; set; } = new();
    public string Provider { get; set; } = "";
    public long DurationMs { get; set; }
    public string? RawText { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime ExtractedAt { get; set; } = DateTime.UtcNow;
}

public class ExtractionRecord
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public string FileName { get; set; } = "";
    public string DocType { get; set; } = "";
    public string Status { get; set; } = "";
    public string Provider { get; set; } = "";
    public bool ReviewRequired { get; set; }
    public double Confidence { get; set; }
    public string FieldsJson { get; set; } = "{}";
    public string FieldConfidenceJson { get; set; } = "{}";
    public string? RawText { get; set; }
    public string? ErrorMessage { get; set; }
    public long DurationMs { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DashboardStats
{
    public int TotalExtractions { get; set; }
    public int PlateCount { get; set; }
    public int MulkiyaCount { get; set; }
    public int GenericDocCount { get; set; }
    public double AvgConfidence { get; set; }
    public int ReviewPending { get; set; }
    public List<ExtractionRecord> Recent { get; set; } = new();
}


public record ExtractionEnvelope<T>
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("fileName")]
    public string FileName { get; init; } = string.Empty;

    [JsonPropertyName("docType")]
    public string DocType { get; init; } = string.Empty; // "Plate" or "Mulkiya"

    [JsonPropertyName("status")]
    public string Status { get; init; } = "Extracted";

    [JsonPropertyName("reviewRequired")]
    public bool ReviewRequired { get; init; }

    [JsonPropertyName("confidence")]
    public double Confidence { get; init; }

    [JsonPropertyName("fields")]
    public T? Fields { get; init; }

    [JsonPropertyName("fieldConfidence")]
    public Dictionary<string, double> FieldConfidence { get; init; } = new();

    [JsonPropertyName("provider")]
    public string Provider { get; init; } = string.Empty;

    [JsonPropertyName("durationMs")]
    public long DurationMs { get; init; }

    [JsonPropertyName("errorMessage")]
    public string? ErrorMessage { get; init; }

    [JsonPropertyName("extractedAt")]
    public DateTime ExtractedAt { get; init; } = DateTime.UtcNow;
}

public record PlateFieldsDto
{
    [JsonPropertyName("emirate")]
    public string? Emirate { get; init; }

    [JsonPropertyName("codeEn")]
    public string? CodeEn { get; init; }

    [JsonPropertyName("codeAr")]
    public string? CodeAr { get; init; }

    [JsonPropertyName("number")]
    public string? Number { get; init; }

    [JsonPropertyName("plateColor")]
    public string? PlateColor { get; init; }

    [JsonPropertyName("plateCategory")]
    public string? PlateCategory { get; init; }

    [JsonPropertyName("plateType")]
    public string? PlateType { get; init; }

    [JsonPropertyName("plateTypeAr")]
    public string? PlateTypeAr { get; init; }

    [JsonPropertyName("notes")]
    public string? Notes { get; init; }
}

public record MulkiyaFieldsDto
{
    [JsonPropertyName("documentSide")]
    public string? DocumentSide { get; init; } // "front", "back", "both"

    [JsonPropertyName("placeOfIssue")]
    public string? PlaceOfIssue { get; init; }

    [JsonPropertyName("plateCode")]
    public string? PlateCode { get; init; }

    [JsonPropertyName("plateNumber")]
    public string? PlateNumber { get; init; }

    [JsonPropertyName("fullPlate")]
    public string? FullPlate { get; init; }

    [JsonPropertyName("plateCategory")]
    public string? PlateCategory { get; init; }

    [JsonPropertyName("plateType")]
    public string? PlateType { get; init; }

    [JsonPropertyName("plateTypeAr")]
    public string? PlateTypeAr { get; init; }

    [JsonPropertyName("tcNo")]
    public string? TcNo { get; init; }

    [JsonPropertyName("ownerNameEn")]
    public string? OwnerNameEn { get; init; }

    [JsonPropertyName("ownerNameAr")]
    public string? OwnerNameAr { get; init; }

    [JsonPropertyName("nationality")]
    public string? Nationality { get; init; }

    [JsonPropertyName("regDate")]
    public string? RegDate { get; init; }

    [JsonPropertyName("expDate")]
    public string? ExpDate { get; init; }

    [JsonPropertyName("insuredBy")]
    public string? InsuredBy { get; init; }

    [JsonPropertyName("insExpDate")]
    public string? InsExpDate { get; init; }

    [JsonPropertyName("insuranceType")]
    public string? InsuranceType { get; init; }

    [JsonPropertyName("policyNo")]
    public string? PolicyNo { get; init; }

    [JsonPropertyName("mortgageBy")]
    public string? MortgageBy { get; init; }

    [JsonPropertyName("remarks")]
    public string? Remarks { get; init; }

    // Back-of-card Vehicle Specs
    [JsonPropertyName("chassisNo")]
    public string? ChassisNo { get; init; }

    [JsonPropertyName("engineNo")]
    public string? EngineNo { get; init; }

    [JsonPropertyName("vehicleMakeModel")]
    public string? VehicleMakeModel { get; init; }

    [JsonPropertyName("modelYear")]
    public string? ModelYear { get; init; }

    [JsonPropertyName("vehicleColor")]
    public string? VehicleColor { get; init; }

    [JsonPropertyName("vehicleType")]
    public string? VehicleType { get; init; }

    [JsonPropertyName("emptyWeight")]
    public string? EmptyWeight { get; init; }

    [JsonPropertyName("grossWeight")]
    public string? GrossWeight { get; init; }

    [JsonPropertyName("passengers")]
    public int? Passengers { get; init; }

    [JsonPropertyName("originCountry")]
    public string? OriginCountry { get; init; }
}
