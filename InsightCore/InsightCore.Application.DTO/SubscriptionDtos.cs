using System;

namespace InsightCore.Application.DTO
{
    /// <summary>
    /// DTO público de un plan del catálogo.
    /// </summary>
    public class PlanDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal MonthlyPriceUsd { get; set; }
        public decimal QuarterlyPriceUsd { get; set; }
        public decimal YearlyPriceUsd { get; set; }
        public int MaxActiveStudents { get; set; }
        public int MaxCustomVideos { get; set; }
        public bool CanAccessHdLibrary { get; set; }
        public bool IsFounderOffer { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Estado efectivo de membresía, vigencia y cuotas de uso de un entrenador.
    /// También es consultado indirectamente para determinar si sus alumnos pueden ver videos HD.
    /// </summary>
    public class CoachEntitlementDto
    {
        public int? SubscriptionId { get; set; }
        public int CoachId { get; set; }
        public int? PlanId { get; set; }
        public string PlanCode { get; set; } = "free";
        public string PlanName { get; set; } = "Gratis";
        public string? BillingCycle { get; set; }
        public string Status { get; set; } = "Free";
        public bool IsPaidActive { get; set; }
        public bool IsInGracePeriod { get; set; }
        public bool IsBetaOverride { get; set; }
        public bool IsFounderLocked { get; set; }
        public decimal? LockedPriceUsd { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
        public DateTime? GraceEndsAt { get; set; }
        public int DaysRemaining { get; set; }
        public int MaxActiveStudents { get; set; } = 5;
        public int CurrentActiveStudents { get; set; }
        public int MaxCustomVideos { get; set; }
        public int CurrentCustomVideos { get; set; }
        public bool CanAccessHdVideos { get; set; }
        public bool CanUploadVideos { get; set; }
    }

    /// <summary>
    /// Vista consolidada por entrenador para el panel de administración de membresías.
    /// </summary>
    public class AdminCoachSubscriptionItemDto
    {
        public int CoachId { get; set; }
        public int UserId { get; set; }
        public string CoachName { get; set; } = string.Empty;
        public string CoachEmail { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public int? SubscriptionId { get; set; }
        public int? PlanId { get; set; }
        public string PlanCode { get; set; } = "free";
        public string PlanName { get; set; } = "Gratis";
        public string? BillingCycle { get; set; }
        public string Status { get; set; } = "Free";
        public bool IsPaidActive { get; set; }
        public bool IsInGracePeriod { get; set; }
        public bool IsFounderLocked { get; set; }
        public decimal? LockedPriceUsd { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
        public DateTime? GraceEndsAt { get; set; }
        public int DaysRemaining { get; set; }
        public int? LastPaymentId { get; set; }
        public int? GrantedByAdminUserId { get; set; }
        public string? Notes { get; set; }
        public int CurrentActiveStudents { get; set; }
        public int MaxActiveStudents { get; set; } = 5;
        public int CurrentCustomVideos { get; set; }
        public int MaxCustomVideos { get; set; }
    }

    /// <summary>
    /// DTO para otorgar, extender o cancelar manualmente una membresía desde el panel Admin.
    /// </summary>
    public class GrantCoachSubscriptionDto
    {
        public int CoachId { get; set; }

        /// <summary>Código del plan destino (p. ej. "founder_t1"). Por defecto "founder_t1".</summary>
        public string PlanCode { get; set; } = "founder_t1";

        /// <summary>1=Monthly, 2=Quarterly, 3=Yearly.</summary>
        public int BillingCycle { get; set; } = 1;

        /// <summary>Duración opcional en meses. Si es null se calcula según BillingCycle (1, 3 o 12).</summary>
        public int? DurationMonths { get; set; }

        /// <summary>"grant" (activar/extender) o "cancel" (cancelar membresía vigente).</summary>
        public string Action { get; set; } = "grant";

        public int? AdminUserId { get; set; }
        public string? Notes { get; set; }
    }
}
