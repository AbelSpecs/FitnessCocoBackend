using AutoMapper;
using InsightCore.Application.DTO;
using InsightCore.Application.Interface.Persistence;
using InsightCore.Application.UseCases.Exercises.Commands.CreateExerciseCommand;
using InsightCore.Application.UseCases.Exercises.Commands.DeleteExerciseCommand;
using InsightCore.Application.UseCases.Exercises.Commands.UpdateExerciseCommand;
using InsightCore.Domain.Entities;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InsightCore.Application.Tests
{
    public class SupervisorPermissionsTests
    {
        private readonly Mock<IExercisesRepository> _exercisesRepo = new();
        private readonly Mock<IMuscleGroupsRepository> _muscleGroupsRepo = new();
        private readonly Mock<IUsersRepository> _usersRepo = new();
        private readonly Mock<ICoachesRepository> _coachesRepo = new();
        private readonly IMapper _mapper;

        public SupervisorPermissionsTests()
        {
            var cfg = new MapperConfiguration(c =>
            {
                c.CreateMap<ExerciseCreateDto, Exercise>();
                c.CreateMap<ExerciseUpdateDto, Exercise>();
                c.CreateMap<Exercise, ExerciseDto>()
                    .ForMember(d => d.MuscleGroup, o => o.MapFrom(s => s.MuscleGroup != null ? s.MuscleGroup.Name : null));
            });
            _mapper = cfg.CreateMapper();
        }

        private static User BuildUser(int id, bool isAdmin, bool isSupervisor) => new()
        {
            Id = id,
            FirstName = "Test",
            LastName = "User",
            UserName = $"user{id}",
            Email = $"user{id}@pyrosfit.com",
            Password = "hash",
            Birthdate = new DateTime(1995, 1, 1),
            IsAdmin = isAdmin,
            IsSupervisor = isSupervisor
        };

        [Fact]
        public async Task Supervisor_CanCreateGeneralExercise()
        {
            var supervisor = BuildUser(20, isAdmin: false, isSupervisor: true);
            _usersRepo.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(supervisor);
            _muscleGroupsRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new MuscleGroup { Id = 1, Name = "Pecho" });
            _exercisesRepo.Setup(r => r.InsertAsync(It.IsAny<Exercise>()))
                .ReturnsAsync((Exercise e) => { e.Id = 99; return e; });
            _exercisesRepo.Setup(r => r.GetByIdAsync(99))
                .ReturnsAsync(new Exercise { Id = 99, Name = "Press Base", MuscleGroupId = 1, CoachId = null, IsCustom = false });

            var handler = new CreateExerciseCommandHandler(
                _exercisesRepo.Object, _muscleGroupsRepo.Object, _usersRepo.Object, _coachesRepo.Object, _mapper);

            var result = await handler.Handle(new CreateExerciseCommand
            {
                RequesterUserId = 20,
                Exercise = new ExerciseCreateDto { Name = "Press Base", MuscleGroupId = 1, CoachId = null, IsCustom = false }
            }, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Null(result.Data!.CoachId);
        }

        [Fact]
        public async Task Supervisor_CanUpdateGeneralExercise()
        {
            var supervisor = BuildUser(20, isAdmin: false, isSupervisor: true);
            var existing = new Exercise { Id = 50, Name = "Sentadilla", MuscleGroupId = 2, CoachId = null, IsCustom = false };
            _usersRepo.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(supervisor);
            _exercisesRepo.Setup(r => r.GetByIdAsync(50)).ReturnsAsync(existing);
            _muscleGroupsRepo.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(new MuscleGroup { Id = 2, Name = "Piernas" });
            _exercisesRepo.Setup(r => r.UpdateAsync(It.IsAny<Exercise>())).ReturnsAsync(true);

            var handler = new UpdateExerciseCommandHandler(
                _exercisesRepo.Object, _muscleGroupsRepo.Object, _usersRepo.Object, _coachesRepo.Object, _mapper);

            var result = await handler.Handle(new UpdateExerciseCommand
            {
                Id = 50,
                RequesterUserId = 20,
                Exercise = new ExerciseUpdateDto { Name = "Sentadilla Libre", MuscleGroupId = 2, Description = "Técnica base" }
            }, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal("Sentadilla Libre", result.Data!.Name);
            Assert.Null(result.Data.CoachId);
        }

        [Fact]
        public async Task Supervisor_CannotDeleteGeneralExercise()
        {
            var supervisor = BuildUser(20, isAdmin: false, isSupervisor: true);
            var existing = new Exercise { Id = 50, Name = "Sentadilla", MuscleGroupId = 2, CoachId = null, IsCustom = false };
            _usersRepo.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(supervisor);
            _exercisesRepo.Setup(r => r.GetByIdAsync(50)).ReturnsAsync(existing);

            var handler = new DeleteExerciseCommandHandler(
                _exercisesRepo.Object, _usersRepo.Object, _coachesRepo.Object);

            var result = await handler.Handle(new DeleteExerciseCommand
            {
                Id = 50,
                RequesterUserId = 20
            }, CancellationToken.None);

            Assert.False(result.IsSuccess);
            Assert.Contains("No tienes permisos", result.Message);
            _exercisesRepo.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task Admin_CanDeleteGeneralExercise()
        {
            var admin = BuildUser(1, isAdmin: true, isSupervisor: false);
            var existing = new Exercise { Id = 50, Name = "Sentadilla", MuscleGroupId = 2, CoachId = null, IsCustom = false };
            _usersRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(admin);
            _exercisesRepo.Setup(r => r.GetByIdAsync(50)).ReturnsAsync(existing);
            _exercisesRepo.Setup(r => r.DeleteAsync(50)).ReturnsAsync(true);

            var handler = new DeleteExerciseCommandHandler(
                _exercisesRepo.Object, _usersRepo.Object, _coachesRepo.Object);

            var result = await handler.Handle(new DeleteExerciseCommand
            {
                Id = 50,
                RequesterUserId = 1
            }, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.True(result.Data);
        }
    }
}

