using InsightCore.Domain.Common;
using InsightCore.Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsightCore.Domain.Entities
{
    /// <summary>
    /// Suscripción / membresía de un entrenador (vigente o histórica).
    /// </summary>
    [Table("CoachSubscriptions")]
    public class CoachSubscription : BaseEntity
    {
        [Required]
        [Column("CoachId")]
        public int CoachId { get; set; }

        [Required]
        [Column("PlanId")]
        public int PlanId { get; set; }

        [Required]
        [Column("BillingCycle")]
        public BillingCycle BillingCycle { get; set; } = BillingCycle.Monthly;

        [Required]
        [Column("Status")]
        public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;

        [Required]
        [Column("StartsAt")]
        public DateTime StartsAt { get; set; } = DateTime.UtcNow;

        [Required]
        [Column("EndsAt")]
        public DateTime EndsAt { get; set; }

        [Column("GraceEndsAt")]
        public DateTime? GraceEndsAt { get; set; }

        [Column("IsFounderLocked")]
        public bool IsFounderLocked { get; set; } = false;

        [Column("LockedPriceUsd", TypeName = "decimal(10,2)")]
        public decimal? LockedPriceUsd { get; set; }

        [Column("LastPaymentId")]
        public int? LastPaymentId { get; set; }

        [Column("GrantedByAdminUserId")]
        public int? GrantedByAdminUserId { get; set; }

        [Column("Notes")]
        public string? Notes { get; set; }

        [Required]
        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("UpdatedAt")]
        public DateTime? UpdatedAt { get; set; }

        [ForeignKey("CoachId")]
        public virtual Coach? Coach { get; set; }

        [ForeignKey("PlanId")]
        public virtual Plan? Plan { get; set; }

        [ForeignKey("LastPaymentId")]
        public virtual Payment? LastPayment { get; set; }
    }
}
