using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TorqERP.DataModels
{
    public class CreditNote
    {
        public int Id { get; set; }

        public string InternalNumber { get; set; } = string.Empty;

        [Required]
        public string SupplierCreditNumber { get; set; } = string.Empty;

        public CreditNoteStatus Status { get; set; } = CreditNoteStatus.PENDING;

        public int SupplierId { get; set; }
        public Supplier? Supplier { get; set; }

        public int? DeliveryNoteId { get; set; }
        public DeliveryNote? DeliveryNote { get; set; }

        public List<CreditNoteLine> Lines { get; set; } = new();

        [JsonPropertyName("_count")]
        public CreditNoteCount? Count { get; set; }

        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal Subtotal { get; set; }

        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal TaxTotal { get; set; }

        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal Total { get; set; }

        public string? Notes { get; set; }

        public DateTime Date { get; set; } = DateTime.UtcNow;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; }
    }

    public class CreditNoteCount
    {
        public int Lines { get; set; }
    }

    public class CreditNoteLine
    {
        public int Id { get; set; }

        public float Quantity { get; set; } = 1f;

        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal UnitCost { get; set; }

        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal TaxRate { get; set; } = 21.0m;

        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal Discount { get; set; } = 0.0m;

        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal LineTotal { get; set; }

        public int CreditNoteId { get; set; }

        [Required]
        public int ProductId { get; set; }
        public Product? Product { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CreditNoteStatus
    {
        PENDING,
        CONFIRMED,
        CANCELLED
    }
}
