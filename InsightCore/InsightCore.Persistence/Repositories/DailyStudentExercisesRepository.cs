using InsightCore.Application.Interface.Persistence;
using InsightCore.Application.Interface.Presentation;
using InsightCore.Domain.Entities;
using InsightCore.Persistence.Contexts;
using InsightCore.Transversal.Common.Localization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace InsightCore.Persistence.Repositories
{
    public class DailyStudentExercisesRepository : IDailyStudentExercisesRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IFirebaseNotificationService _firebaseNotificationService;
        private readonly IStudentsRepository _studentsRepository;

        public DailyStudentExercisesRepository(ApplicationDbContext context, IFirebaseNotificationService firebaseNotificationService, IStudentsRepository studentsRepository)
        {
            _context = context;
            _firebaseNotificationService = firebaseNotificationService;
            _studentsRepository = studentsRepository;
        }

        public async Task<DailyStudentExercise> GetByIdAsync(int id)
        {   
            return await _context.Set<DailyStudentExercise>()
                .Include(d => d.Exercise)
                .Include(d => d.DailyExerciseSets)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id && d.DeletedAt == null);
        }

        public async Task<IEnumerable<DailyStudentExercise>> GetByStudentAsync(int studentId)
        {
            return await _context.Set<DailyStudentExercise>()
                .Include(d => d.Exercise)
                .Include(d => d.DailyExerciseSets)
                .AsNoTracking()
                .Where(d => d.StudentId == studentId && d.DeletedAt == null)
                .ToListAsync();
        }

        public async Task<IEnumerable<DailyStudentExercise>> GetByStudentAndDateAsync(int studentId, DateTime date)
        {
            // Compare Date only since ScheduledDate is stored as date type
            return await _context.Set<DailyStudentExercise>()
                .Include(d => d.Exercise).ThenInclude(e => e.MuscleGroup)
                .Include(d => d.DailyExerciseSets)
                .AsNoTracking()
                .Where(d => d.StudentId == studentId && d.ScheduledDate.Date == date.Date && d.DeletedAt == null)
                .ToListAsync();
        }

        public async Task<IEnumerable<DailyStudentExercise>> GetByStudentAndDateStartAndEndAsync(int studentId, DateTime dateStart, DateTime dateEnd)
        {
            // Compare Date only since ScheduledDate is stored as date type
            return await _context.Set<DailyStudentExercise>()
                .Include(d => d.Exercise).ThenInclude(e => e.MuscleGroup)
                .Include(d => d.DailyExerciseSets)
                .AsNoTracking()
                .Where(d => d.StudentId == studentId && d.ScheduledDate.Date >= dateStart.Date && d.ScheduledDate.Date <= dateEnd.Date && d.DeletedAt == null)
                .ToListAsync();
        }


        public async Task<DailyStudentExercise> InsertAsync(DailyStudentExercise entity)
        {
            // To avoid issues assigning FK values when children arrive with default IDs,
            // save parent first, then assign parent's Id to children and save them.
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var children = entity.DailyExerciseSets != null ? entity.DailyExerciseSets.ToList() : null;

                    // detach children before inserting parent
                    entity.DailyExerciseSets = new List<DailyExerciseSet>();

                    await _context.Set<DailyStudentExercise>().AddAsync(entity);
                    await _context.SaveChangesAsync();

                    if (children != null && children.Any())
                    {
                        foreach (var c in children)
                        {
                            c.DailyStudentExerciseId = entity.Id;
                            // ensure navigation points to parent
                            c.DailyStudentExercise = entity;
                            await _context.Set<DailyExerciseSet>().AddAsync(c);
                        }
                        await _context.SaveChangesAsync();
                        entity.DailyExerciseSets = children;
                    }

                    await transaction.CommitAsync();

                    try
                    {
                        var student = await _studentsRepository.GetByIdAsync(entity.StudentId);
                        if (student != null)
                        {
                            var userLang = await _context.Users.AsNoTracking()
                                .Where(u => u.Id == student.UserId)
                                .Select(u => u.PreferredLanguage)
                                .FirstOrDefaultAsync();

                            if (string.IsNullOrWhiteSpace(userLang))
                            {
                                userLang = await _context.UserDeviceTokens.AsNoTracking()
                                    .Where(t => t.UserId == student.UserId && t.IsActive && t.Language != null)
                                    .OrderByDescending(t => t.UpdatedAt)
                                    .Select(t => t.Language)
                                    .FirstOrDefaultAsync();
                            }

                            var recipientLang = LanguageHelper.ResolveForRecipient(userLang);
                            var isEn = LanguageHelper.IsEnglish(recipientLang);
                            var pushTitle = isEn
                                ? "New Exercise Assigned!"
                                : "Nuevo Ejercicio Asignado!!";
                            var pushBody = isEn
                                ? $"You have a new exercise scheduled for {entity.ScheduledDate.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture)}."
                                : $"Tienes un nuevo ejercicio programado para el {entity.ScheduledDate:dd/MM/yyyy}.";

                            await _firebaseNotificationService.SendPushToUserAsync(
                                userId: student.UserId,
                                title: pushTitle,
                                body: pushBody,
                                data: new Dictionary<string, string>
                                {
                                    { "type", "new_daily_exercise" },
                                    { "studentId", student.Id.ToString() },
                                    { "dayId", entity.ScheduledDate.ToString("yyyy-MM-dd") }
                                }
                            );
                        }
                    }
                    catch
                    {
                        // No interrumpir el flujo principal si falla la notificación push
                    }

                    return entity;
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
        }

        public async Task<bool> UpdateAsync(DailyStudentExercise entity)
        {
            _context.Set<DailyStudentExercise>().Update(entity);
            var rows = await _context.SaveChangesAsync();
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _context.Set<DailyStudentExercise>().FindAsync(id);
            if (existing == null) return false;
            // Soft delete: set DeletedAt timestamp
            existing.DeletedAt = DateTime.UtcNow;
            _context.Set<DailyStudentExercise>().Update(existing);
            var rows = await _context.SaveChangesAsync();
            return rows > 0;
        }
    }
}
