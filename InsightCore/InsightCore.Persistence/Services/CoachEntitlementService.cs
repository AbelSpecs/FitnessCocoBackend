using InsightCore.Application.DTO;
using InsightCore.Application.Interface.Persistence;
using InsightCore.Domain.Entities;
using InsightCore.Domain.Enums;
using InsightCore.Persistence.Contexts;
using InsightCore.Transversal.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InsightCore.Persistence.Services
{
    /// <summary>
    /// Implementación centralizada de evaluación de membresías, activación desde pagos aprobados
    /// y gestión administrativa para entrenadores.
    /// </summary>
    public class CoachEntitlementService : ICoachEntitlementService
    {
        private readonly ApplicationDbContext _context;
        private readonly bool _betaFreeVideoAccessEnabled;
        private readonly int _gracePeriodDays;

        public CoachEntitlementService(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;

            var betaRaw = configuration["MembershipSettings:BetaFreeVideoAccessEnabled"];
            _betaFreeVideoAccessEnabled = !bool.TryParse(betaRaw, out var betaEnabled) || betaEnabled;

            var graceRaw = configuration["MembershipSettings:GracePeriodDays"];
            _gracePeriodDays = int.TryParse(graceRaw, out var graceDays) ? Math.Max(0, graceDays) : 3;
        }

        public async Task<CoachEntitlementDto> GetByCoachIdAsync(int coachId, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var freePlan = await _context.Plans
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Code == "free", cancellationToken);

            var latestSub = await _context.CoachSubscriptions
                .Include(s => s.Plan)
                .AsNoTracking()
                .Where(s => s.CoachId == coachId)
                .OrderByDescending(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod ? 1 : 0)
                .ThenByDescending(s => s.EndsAt)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            var activeStudentsCount = await _context.CoachStudents
                .AsNoTracking()
                .CountAsync(cs => cs.CoachId == coachId && cs.Status, cancellationToken);

            var customVideosCount = await _context.Exercises
                .AsNoTracking()
                .CountAsync(e => e.CoachId == coachId && !string.IsNullOrWhiteSpace(e.VideoKey), cancellationToken);

            return BuildEntitlement(coachId, latestSub, freePlan, activeStudentsCount, customVideosCount, now);
        }

        public async Task<CoachEntitlementDto?> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            var coach = await _context.Coaches
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

            if (coach == null)
                return null;

            return await GetByCoachIdAsync(coach.Id, cancellationToken);
        }

        public async Task<CoachSubscription?> ActivateOrExtendFromPaymentAsync(Payment payment, CancellationToken cancellationToken = default)
        {
            if (payment == null || !payment.PlanId.HasValue || payment.Status != PaymentStatus.Aprobado)
                return null;

            var coach = await _context.Coaches
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UserId == payment.UserId, cancellationToken);

            if (coach == null)
                return null;

            var plan = await _context.Plans
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == payment.PlanId.Value, cancellationToken);

            if (plan == null)
                return null;

            var cycle = payment.BillingCycle ?? BillingCycle.Monthly;
            var months = ResolveDurationMonths(cycle);
            var lockedPrice = ResolveCyclePrice(plan, cycle);
            var now = DateTime.UtcNow;

            var subscription = await UpsertActiveSubscriptionAsync(
                coachId: coach.Id,
                plan: plan,
                cycle: cycle,
                durationMonths: months,
                lockedPrice: lockedPrice,
                paymentId: payment.Id,
                grantedByAdminUserId: null,
                notes: payment.Notes,
                now: now,
                cancellationToken: cancellationToken);

            return subscription;
        }

        public async Task<Response<CoachEntitlementDto>> GrantOrUpdateManualAsync(
            GrantCoachSubscriptionDto dto,
            CancellationToken cancellationToken = default)
        {
            if (dto == null || dto.CoachId <= 0)
            {
                return new Response<CoachEntitlementDto>
                {
                    IsSuccess = false,
                    Message = "CoachId inválido."
                };
            }

            var coachExists = await _context.Coaches
                .AsNoTracking()
                .AnyAsync(c => c.Id == dto.CoachId, cancellationToken);

            if (!coachExists)
            {
                return new Response<CoachEntitlementDto>
                {
                    IsSuccess = false,
                    Message = $"No se encontró un entrenador con Id {dto.CoachId}."
                };
            }

            var now = DateTime.UtcNow;
            var action = (dto.Action ?? "grant").Trim().ToLowerInvariant();

            if (action == "cancel")
            {
                var currentActive = await _context.CoachSubscriptions
                    .Where(s => s.CoachId == dto.CoachId &&
                               (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod))
                    .ToListAsync(cancellationToken);

                if (currentActive.Count == 0)
                {
                    return new Response<CoachEntitlementDto>
                    {
                        IsSuccess = false,
                        Message = "El entrenador no tiene una membresía vigente para cancelar."
                    };
                }

                foreach (var sub in currentActive)
                {
                    sub.Status = SubscriptionStatus.Cancelled;
                    sub.GrantedByAdminUserId = dto.AdminUserId ?? sub.GrantedByAdminUserId;
                    if (!string.IsNullOrWhiteSpace(dto.Notes))
                        sub.Notes = dto.Notes.Trim();
                    sub.UpdatedAt = now;
                }

                await _context.SaveChangesAsync(cancellationToken);

                var updatedEntitlement = await GetByCoachIdAsync(dto.CoachId, cancellationToken);
                return new Response<CoachEntitlementDto>
                {
                    IsSuccess = true,
                    Data = updatedEntitlement,
                    Message = "Membresía cancelada correctamente."
                };
            }

            var targetCode = string.IsNullOrWhiteSpace(dto.PlanCode) ? "founder_t1" : dto.PlanCode.Trim().ToLowerInvariant();
            var plan = await _context.Plans
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Code.ToLower() == targetCode, cancellationToken);

            if (plan == null)
            {
                return new Response<CoachEntitlementDto>
                {
                    IsSuccess = false,
                    Message = $"No se encontró el plan '{dto.PlanCode}'."
                };
            }

            if (plan.Code.Equals("free", StringComparison.OrdinalIgnoreCase))
            {
                // Pasar a Free equivale a cancelar suscripciones pagas vigentes
                var currentActive = await _context.CoachSubscriptions
                    .Where(s => s.CoachId == dto.CoachId &&
                               (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod))
                    .ToListAsync(cancellationToken);

                foreach (var sub in currentActive)
                {
                    sub.Status = SubscriptionStatus.Cancelled;
                    sub.GrantedByAdminUserId = dto.AdminUserId ?? sub.GrantedByAdminUserId;
                    if (!string.IsNullOrWhiteSpace(dto.Notes))
                        sub.Notes = dto.Notes.Trim();
                    sub.UpdatedAt = now;
                }

                await _context.SaveChangesAsync(cancellationToken);

                var freeEntitlement = await GetByCoachIdAsync(dto.CoachId, cancellationToken);
                return new Response<CoachEntitlementDto>
                {
                    IsSuccess = true,
                    Data = freeEntitlement,
                    Message = "El entrenador regresó al plan Gratis."
                };
            }

            var cycle = Enum.IsDefined(typeof(BillingCycle), dto.BillingCycle)
                ? (BillingCycle)dto.BillingCycle
                : BillingCycle.Monthly;

            var durationMonths = dto.DurationMonths.HasValue && dto.DurationMonths.Value > 0
                ? dto.DurationMonths.Value
                : ResolveDurationMonths(cycle);

            var lockedPrice = ResolveCyclePrice(plan, cycle);

            await UpsertActiveSubscriptionAsync(
                coachId: dto.CoachId,
                plan: plan,
                cycle: cycle,
                durationMonths: durationMonths,
                lockedPrice: lockedPrice,
                paymentId: null,
                grantedByAdminUserId: dto.AdminUserId,
                notes: string.IsNullOrWhiteSpace(dto.Notes) ? "Asignación manual por administrador" : dto.Notes.Trim(),
                now: now,
                cancellationToken: cancellationToken);

            var entitlement = await GetByCoachIdAsync(dto.CoachId, cancellationToken);
            return new Response<CoachEntitlementDto>
            {
                IsSuccess = true,
                Data = entitlement,
                Message = $"Membresía '{plan.Name}' activada/extendida por {durationMonths} mes(es)."
            };
        }

        public async Task<PagedResult<AdminCoachSubscriptionItemDto>> GetAdminSubscriptionsAsync(
            string? status,
            string? planCode,
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);
            var now = DateTime.UtcNow;

            var freePlan = await _context.Plans
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Code == "free", cancellationToken);

            var coachesQuery =
                from c in _context.Coaches.AsNoTracking()
                join u in _context.Users.AsNoTracking() on c.UserId equals u.Id
                where u.DeletedDate == null
                select new
                {
                    CoachId = c.Id,
                    UserId = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    UserName = u.UserName
                };

            var trimmedSearch = (search ?? string.Empty).Trim().ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(trimmedSearch))
            {
                var isNumeric = int.TryParse(trimmedSearch.TrimStart('#'), out var numericId);
                coachesQuery = coachesQuery.Where(x =>
                    x.FirstName.ToLower().Contains(trimmedSearch) ||
                    x.LastName.ToLower().Contains(trimmedSearch) ||
                    (x.FirstName + " " + x.LastName).ToLower().Contains(trimmedSearch) ||
                    x.Email.ToLower().Contains(trimmedSearch) ||
                    x.UserName.ToLower().Contains(trimmedSearch) ||
                    (isNumeric && (x.CoachId == numericId || x.UserId == numericId)));
            }

            var coaches = await coachesQuery.ToListAsync(cancellationToken);
            if (coaches.Count == 0)
            {
                return new PagedResult<AdminCoachSubscriptionItemDto>(
                    Array.Empty<AdminCoachSubscriptionItemDto>(), 0, page, pageSize);
            }

            var coachIds = coaches.Select(c => c.CoachId).ToList();

            var allSubs = await _context.CoachSubscriptions
                .Include(s => s.Plan)
                .AsNoTracking()
                .Where(s => coachIds.Contains(s.CoachId))
                .ToListAsync(cancellationToken);

            var latestSubByCoach = allSubs
                .GroupBy(s => s.CoachId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod ? 1 : 0)
                          .ThenByDescending(s => s.EndsAt)
                          .ThenByDescending(s => s.Id)
                          .First());

            var studentCounts = await _context.CoachStudents
                .AsNoTracking()
                .Where(cs => coachIds.Contains(cs.CoachId) && cs.Status)
                .GroupBy(cs => cs.CoachId)
                .Select(g => new { CoachId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CoachId, x => x.Count, cancellationToken);

            var videoCounts = await _context.Exercises
                .AsNoTracking()
                .Where(e => e.CoachId.HasValue && coachIds.Contains(e.CoachId.Value) && !string.IsNullOrWhiteSpace(e.VideoKey))
                .GroupBy(e => e.CoachId!.Value)
                .Select(g => new { CoachId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CoachId, x => x.Count, cancellationToken);

            var items = new List<AdminCoachSubscriptionItemDto>(coaches.Count);
            foreach (var c in coaches)
            {
                latestSubByCoach.TryGetValue(c.CoachId, out var sub);
                studentCounts.TryGetValue(c.CoachId, out var activeStudents);
                videoCounts.TryGetValue(c.CoachId, out var customVideos);

                var ent = BuildEntitlement(c.CoachId, sub, freePlan, activeStudents, customVideos, now);

                items.Add(new AdminCoachSubscriptionItemDto
                {
                    CoachId = c.CoachId,
                    UserId = c.UserId,
                    CoachName = $"{c.FirstName} {c.LastName}".Trim(),
                    CoachEmail = c.Email,
                    UserName = c.UserName,
                    SubscriptionId = ent.SubscriptionId,
                    PlanId = ent.PlanId,
                    PlanCode = ent.PlanCode,
                    PlanName = ent.PlanName,
                    BillingCycle = ent.BillingCycle,
                    Status = ent.Status,
                    IsPaidActive = ent.IsPaidActive,
                    IsInGracePeriod = ent.IsInGracePeriod,
                    IsFounderLocked = ent.IsFounderLocked,
                    LockedPriceUsd = ent.LockedPriceUsd,
                    StartsAt = ent.StartsAt,
                    EndsAt = ent.EndsAt,
                    GraceEndsAt = ent.GraceEndsAt,
                    DaysRemaining = ent.DaysRemaining,
                    LastPaymentId = sub?.LastPaymentId,
                    GrantedByAdminUserId = sub?.GrantedByAdminUserId,
                    Notes = sub?.Notes,
                    CurrentActiveStudents = ent.CurrentActiveStudents,
                    MaxActiveStudents = ent.MaxActiveStudents,
                    CurrentCustomVideos = ent.CurrentCustomVideos,
                    MaxCustomVideos = ent.MaxCustomVideos
                });
            }

            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                items = items
                    .Where(x => x.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(planCode) && !planCode.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                items = items
                    .Where(x => x.PlanCode.Equals(planCode.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // Priorizar membresías en gracia y activas próximas a vencer, luego por nombre
            var ordered = items
                .OrderByDescending(x => x.IsInGracePeriod ? 3 : x.IsPaidActive ? 2 : x.Status == "Expired" ? 1 : 0)
                .ThenBy(x => x.EndsAt ?? DateTime.MaxValue)
                .ThenBy(x => x.CoachName)
                .ToList();

            var totalCount = ordered.Count;
            var pagedItems = ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new PagedResult<AdminCoachSubscriptionItemDto>(pagedItems, totalCount, page, pageSize);
        }

        // ── Helpers privados ─────────────────────────────────────────────────────

        private async Task<CoachSubscription> UpsertActiveSubscriptionAsync(
            int coachId,
            Plan plan,
            BillingCycle cycle,
            int durationMonths,
            decimal lockedPrice,
            int? paymentId,
            int? grantedByAdminUserId,
            string? notes,
            DateTime now,
            CancellationToken cancellationToken)
        {
            var current = await _context.CoachSubscriptions
                .Where(s => s.CoachId == coachId &&
                           (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod))
                .OrderByDescending(s => s.EndsAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (current != null)
            {
                var effectiveGraceEnd = current.GraceEndsAt ?? current.EndsAt.AddDays(_gracePeriodDays);
                var isAlreadyExpired = effectiveGraceEnd <= now;

                if (isAlreadyExpired)
                {
                    // Marcar el vencido antes de insertar uno nuevo para respetar el índice único parcial
                    current.Status = SubscriptionStatus.Expired;
                    current.UpdatedAt = now;
                    await _context.SaveChangesAsync(cancellationToken);
                }
                else if (current.PlanId == plan.Id)
                {
                    // Renovación / extensión acumulativa sin perder días restantes
                    var baseDate = current.EndsAt > now ? current.EndsAt : now;
                    current.EndsAt = baseDate.AddMonths(durationMonths);
                    current.GraceEndsAt = current.EndsAt.AddDays(_gracePeriodDays);
                    current.BillingCycle = cycle;
                    current.Status = SubscriptionStatus.Active;
                    if (paymentId.HasValue)
                        current.LastPaymentId = paymentId.Value;
                    if (grantedByAdminUserId.HasValue)
                        current.GrantedByAdminUserId = grantedByAdminUserId.Value;
                    if (plan.IsFounderOffer)
                    {
                        current.IsFounderLocked = true;
                        current.LockedPriceUsd ??= lockedPrice;
                    }
                    if (!string.IsNullOrWhiteSpace(notes))
                        current.Notes = notes;
                    current.UpdatedAt = now;

                    await _context.SaveChangesAsync(cancellationToken);
                    return current;
                }
                else
                {
                    // Cambio de plan: cerrar el anterior para mantener historial
                    current.Status = SubscriptionStatus.Cancelled;
                    current.UpdatedAt = now;
                    await _context.SaveChangesAsync(cancellationToken);
                }
            }

            var newEndsAt = now.AddMonths(durationMonths);
            var created = new CoachSubscription
            {
                CoachId = coachId,
                PlanId = plan.Id,
                BillingCycle = cycle,
                Status = SubscriptionStatus.Active,
                StartsAt = now,
                EndsAt = newEndsAt,
                GraceEndsAt = newEndsAt.AddDays(_gracePeriodDays),
                IsFounderLocked = plan.IsFounderOffer,
                LockedPriceUsd = plan.IsFounderOffer ? lockedPrice : null,
                LastPaymentId = paymentId,
                GrantedByAdminUserId = grantedByAdminUserId,
                Notes = notes,
                CreatedAt = now
            };

            await _context.CoachSubscriptions.AddAsync(created, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return created;
        }

        private CoachEntitlementDto BuildEntitlement(
            int coachId,
            CoachSubscription? sub,
            Plan? freePlan,
            int activeStudentsCount,
            int customVideosCount,
            DateTime now)
        {
            var freeMaxStudents = freePlan?.MaxActiveStudents ?? 5;
            var freeMaxVideos = freePlan?.MaxCustomVideos ?? 0;
            var freeHdLibrary = freePlan?.CanAccessHdLibrary ?? false;
            var freePlanId = freePlan?.Id;
            var freePlanCode = freePlan?.Code ?? "free";
            var freePlanName = freePlan?.Name ?? "Gratis";

            if (sub == null)
            {
                var canAccessHd = freeHdLibrary || _betaFreeVideoAccessEnabled;
                return new CoachEntitlementDto
                {
                    CoachId = coachId,
                    PlanId = freePlanId,
                    PlanCode = freePlanCode,
                    PlanName = freePlanName,
                    Status = "Free",
                    IsPaidActive = false,
                    IsInGracePeriod = false,
                    IsBetaOverride = !freeHdLibrary && _betaFreeVideoAccessEnabled,
                    IsFounderLocked = false,
                    DaysRemaining = 0,
                    MaxActiveStudents = freeMaxStudents,
                    CurrentActiveStudents = activeStudentsCount,
                    MaxCustomVideos = freeMaxVideos,
                    CurrentCustomVideos = customVideosCount,
                    CanAccessHdVideos = canAccessHd,
                    CanUploadVideos = freeMaxVideos > 0 || _betaFreeVideoAccessEnabled
                };
            }

            string effectiveStatus;
            bool isPaidActive = false;
            bool isInGracePeriod = false;
            int daysRemaining = 0;

            var graceEndsAt = sub.GraceEndsAt ?? sub.EndsAt.AddDays(_gracePeriodDays);

            if (sub.Status == SubscriptionStatus.Cancelled)
            {
                effectiveStatus = "Cancelled";
            }
            else if (sub.Status == SubscriptionStatus.Pending)
            {
                effectiveStatus = "Pending";
            }
            else if (sub.Status == SubscriptionStatus.Active || sub.Status == SubscriptionStatus.GracePeriod)
            {
                if (sub.EndsAt > now)
                {
                    effectiveStatus = "Active";
                    isPaidActive = true;
                    daysRemaining = Math.Max(1, (int)Math.Ceiling((sub.EndsAt - now).TotalDays));
                }
                else if (graceEndsAt > now)
                {
                    effectiveStatus = "GracePeriod";
                    isPaidActive = true;
                    isInGracePeriod = true;
                    daysRemaining = Math.Max(1, (int)Math.Ceiling((graceEndsAt - now).TotalDays));
                }
                else
                {
                    effectiveStatus = "Expired";
                }
            }
            else
            {
                effectiveStatus = "Expired";
            }

            var plan = isPaidActive ? sub.Plan : freePlan;
            var maxStudents = plan?.MaxActiveStudents ?? (isPaidActive ? 12 : freeMaxStudents);
            var maxVideos = plan?.MaxCustomVideos ?? (isPaidActive ? 15 : freeMaxVideos);
            var planHdLibrary = plan?.CanAccessHdLibrary ?? isPaidActive;
            var canAccessHdEffective = planHdLibrary || _betaFreeVideoAccessEnabled;

            return new CoachEntitlementDto
            {
                SubscriptionId = sub.Id,
                CoachId = coachId,
                PlanId = isPaidActive ? sub.PlanId : freePlanId,
                PlanCode = isPaidActive ? (sub.Plan?.Code ?? "founder_t1") : freePlanCode,
                PlanName = isPaidActive ? (sub.Plan?.Name ?? "Founder") : freePlanName,
                BillingCycle = sub.BillingCycle.ToString(),
                Status = effectiveStatus,
                IsPaidActive = isPaidActive,
                IsInGracePeriod = isInGracePeriod,
                IsBetaOverride = !planHdLibrary && _betaFreeVideoAccessEnabled,
                IsFounderLocked = sub.IsFounderLocked,
                LockedPriceUsd = sub.LockedPriceUsd,
                StartsAt = sub.StartsAt,
                EndsAt = sub.EndsAt,
                GraceEndsAt = graceEndsAt,
                DaysRemaining = daysRemaining,
                MaxActiveStudents = maxStudents,
                CurrentActiveStudents = activeStudentsCount,
                MaxCustomVideos = maxVideos,
                CurrentCustomVideos = customVideosCount,
                CanAccessHdVideos = canAccessHdEffective,
                CanUploadVideos = maxVideos > 0 || _betaFreeVideoAccessEnabled
            };
        }

        private static int ResolveDurationMonths(BillingCycle cycle) => cycle switch
        {
            BillingCycle.Yearly => 12,
            BillingCycle.Quarterly => 3,
            _ => 1
        };

        private static decimal ResolveCyclePrice(Plan plan, BillingCycle cycle) => cycle switch
        {
            BillingCycle.Yearly => plan.YearlyPriceUsd,
            BillingCycle.Quarterly => plan.QuarterlyPriceUsd,
            _ => plan.MonthlyPriceUsd
        };
    }
}
