using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TorqERP.DataModels
{
    public class Vehicle
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public string Plate { get; set; } = string.Empty;

        public string? Brand { get; set; }

        public string? Model { get; set; }

        public int? Year { get; set; }

        public float? Km { get; set; } = 0;

        [Required]
        public int CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        public Customer? Customer { get; set; }

        public List<VehicleKmHistory> KmHistory { get; set; } = new();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class VehicleKmHistory
    {
        public int Id { get; set; }
        public float Km { get; set; }
        public string? Notes { get; set; }
        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
        public int VehicleId { get; set; }
    }
}