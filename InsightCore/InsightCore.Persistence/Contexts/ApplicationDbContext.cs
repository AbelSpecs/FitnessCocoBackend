using InsightCore.Domain.Entities;
using PyrosFit.Domain.Entities;
using InsightCore.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using System.Reflection.Emit;

namespace InsightCore.Persistence.Contexts
{
    public class ApplicationDbContext : DbContext
    {
        public readonly AuditableEntitySaveChangesInterceptor _auditableEntitySaveChangesInterceptor;
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, AuditableEntitySaveChangesInterceptor auditableEntitySaveChangesInterceptor) : base(options)
        {
            _auditableEntitySaveChangesInterceptor = auditableEntitySaveChangesInterceptor;
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Country> Countries { get; set; }
        public DbSet<City> Cities { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Coach> Coaches { get; set; }
        public DbSet<CoachQRToken> CoachQRTokens { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<StudentStreak> StudentStreaks { get; set; }
        public DbSet<SystemJobLog> SystemJobLogs { get; set; }
        public DbSet<StreakLog> StreakLogs { get; set; }
        public DbSet<StreakActivityTypeEntity> StreakActivityTypes { get; set; }
        public DbSet<CoachStudent> CoachStudents { get; set; }
        public DbSet<Exercise> Exercises { get; set; }
        public DbSet<DailyStudentExercise>  DailyStudentExercises { get; set; }
        public DbSet<Gym> Gyms { get; set; }
        public DbSet<MuscleGroup> MuscleGroups { get; set; }
        public DbSet<UserDeviceToken> UserDeviceTokens { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Plan> Plans { get; set; }
        public DbSet<CoachSubscription> CoachSubscriptions { get; set; }
        public DbSet<Ticket> Tickets { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<User>().ToTable("Users");
            builder.Entity<Country>().ToTable("Countries");
            builder.Entity<City>().ToTable("Cities");
            builder.Entity<Student>(entity =>
            {
                entity.ToTable("Students");

                entity.Property(p => p.Weight)
                      .HasPrecision(5, 2);

                entity.Property(p => p.Height)
                      .HasPrecision(4, 2);

                entity.Property(p => p.BodyFatPercentage)
                      .HasPrecision(5, 2);
            }); // El punto y coma va aquí al cerrar el bloque principal
            // Configuramos la clave primaria compuesta para la tabla intermedia
            builder.Entity<CoachStudent>()
                .HasKey(cs => new { cs.CoachId, cs.StudentId });
            builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

            // Seed catalog StreakActivityTypes
            builder.Entity<StreakActivityTypeEntity>().ToTable("StreakActivityTypes").HasData(
                new StreakActivityTypeEntity { Id = 1, Code = "WORKOUT_COMPLETED", Name = "Workout Completed", Description = "Alumno completó un entrenamiento" },
                new StreakActivityTypeEntity { Id = 2, Code = "FREEZE_SHIELD_USED", Name = "Freeze Shield Used", Description = "Se usó un escudo para mantener la racha" },
                new StreakActivityTypeEntity { Id = 3, Code = "REST_DAY", Name = "Rest Day", Description = "Día de descanso" },
                new StreakActivityTypeEntity { Id = 4, Code = "STREAK_RESET", Name = "Streak Reset", Description = "Reinicio de racha" },
                new StreakActivityTypeEntity { Id = 5, Code = "MANUAL_ADJUSTMENT", Name = "Manual Adjustment", Description = "Ajuste manual de la racha" }
            );

            // SystemJobLogs table for idempotent background jobs
            builder.Entity<SystemJobLog>(entity =>
            {
                entity.ToTable("SystemJobLogs");
                entity.HasKey(e => e.Period);
                entity.Property(e => e.Period).HasMaxLength(7).IsRequired();
                entity.Property(e => e.JobName).HasMaxLength(200).IsRequired();
                entity.Property(e => e.CreatedAt).HasColumnType("timestamptz").IsRequired();
                entity.Property(e => e.CompletedAt).HasColumnType("timestamptz");
                entity.Property(e => e.Notes).HasColumnType("text");
            });

            // for push notifications
            builder.Entity<UserDeviceToken>(entity =>
            {
                entity.ToTable("UserDeviceTokens");
                entity.HasIndex(e => new { e.UserId, e.FcmToken }).IsUnique();
                entity.HasIndex(e => e.UserId).HasFilter("[IsActive] = 1");
            });

            // Tickets table for bug reporting
            builder.Entity<Ticket>(entity =>
            {
                entity.ToTable("Tickets");
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.IsAddressed);
                entity.Property(e => e.IsAddressed).HasDefaultValue(false);
                entity.Property(e => e.CreatedAt).HasColumnType("timestamptz").HasDefaultValueSql("NOW()");
                entity.Property(e => e.AddressedAt).HasColumnType("timestamptz");
            });

            base.OnModelCreating(builder);

            // Configure relationships
            builder.Entity<User>()
                .HasOne(u => u.Country)
                .WithMany()
                .HasForeignKey(u => u.CountryId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<User>()
                .HasOne(u => u.City)
                .WithMany()
                .HasForeignKey(u => u.CityId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Student>()
            .HasOne<User>()
            .WithOne() // un usuario solo puede ser un estudiante
            .HasForeignKey<Student>(s => s.UserId);

            builder.Entity<Coach>()
                .HasOne<User>()
                .WithOne() // un usuario solo puede ser un coach
                .HasForeignKey<Coach>(c => c.UserId);


            // Configuración para convertir todas las propiedades DateTime a UTC
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                var properties = entityType.GetProperties()
                    .Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?));

                foreach (var property in properties)
                {
                    property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                        v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
                        v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc)));
                }
            }
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.AddInterceptors(_auditableEntitySaveChangesInterceptor);
            optionsBuilder.EnableSensitiveDataLogging();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}
