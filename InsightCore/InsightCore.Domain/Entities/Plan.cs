using InsightCore.Domain.Common;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsightCore.Domain.Entities
{
    /// <summary>
    /// Catálogo de planes de membresía exclusivos para entrenadores en PyrosFit.
    /// </summary>
    [Table("Plans")]
    public class Plan : BaseEntity
    {
        [Required]
        [MaxLength(50)]
        [Column("Code")]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        [Column("Name")]
        public string Name { get; set; } = string.Empty;

        [Column("Description")]
        public string? Description { get; set; }

        [Column("MonthlyPriceUsd", TypeName = "decimal(10,2)")]
        public decimal MonthlyPriceUsd { get; set; }

        [Column("QuarterlyPriceUsd", TypeName = "decimal(10,2)")]
        public decimal QuarterlyPriceUsd { get; set; }

        [Column("YearlyPriceUsd", TypeName = "decimal(10,2)")]
        public decimal YearlyPriceUsd { get; set; }

        [Column("MaxActiveStudents")]
        public int MaxActiveStudents { get; set; } = 5;

        [Column("MaxCustomVideos")]
        public int MaxCustomVideos { get; set; } = 0;

        [Column("CanAccessHdLibrary")]
        public bool CanAccessHdLibrary { get; set; } = false;

        [Column("IsFounderOffer")]
        public bool IsFounderOffer { get; set; } = false;

        [Column("IsActive")]
        public bool IsActive { get; set; } = true;

        [Required]
        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("UpdatedAt")]
        public DateTime? UpdatedAt { get; set; }
    }
}
