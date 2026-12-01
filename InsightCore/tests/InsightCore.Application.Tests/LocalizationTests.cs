using InsightCore.Application.Interface.Persistence;
using InsightCore.Application.UseCases.Common.Services;
using InsightCore.Application.UseCases.Users.Commands.UpdatePreferredLanguageCommand;
using InsightCore.Domain.Entities;
using InsightCore.Transversal.Common.Localization;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InsightCore.Application.Tests
{
    public class LocalizationTests
    {
        [Theory]
        [InlineData("es", "es")]
        [InlineData("es-ES", "es")]
        [InlineData("es-VE,es;q=0.9,en;q=0.8", "es")]
        [InlineData("en", "en")]
        [InlineData("en-US,en;q=0.9", "en")]
        [InlineData("fr-FR,fr;q=0.9", "en")]
        [InlineData("pt-BR", "en")]
        [InlineData("en;q=0.5,es-MX;q=0.9", "es")]
        [InlineData(null, "es")]
        [InlineData("", "es")]
        public void LanguageHelper_Normalize_FollowsRegionalRule(string? input, string expected)
        {
            var actual = LanguageHelper.Normalize(input);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void LanguageHelper_RequestScope_IsolatesAndRestoresLanguage()
        {
            Assert.Equal("es", LanguageHelper.GetCurrentLanguage());
            Assert.Null(LanguageHelper.GetExplicitRequestLanguage());

            using (LanguageHelper.BeginRequestScope("en-US", isExplicit: true))
            {
                Assert.Equal("en", LanguageHelper.GetCurrentLanguage());
                Assert.Equal("en", LanguageHelper.GetExplicitRequestLanguage());
                Assert.Equal("Hello", LanguageHelper.Pick("Hola", "Hello"));
            }

            Assert.Equal("es", LanguageHelper.GetCurrentLanguage());
            Assert.Null(LanguageHelper.GetExplicitRequestLanguage());
        }

        [Fact]
        public void CatalogTranslations_TranslatesMuscleGroupsAndCountriesInEnglish()
        {
            using (LanguageHelper.BeginRequestScope("en", isExplicit: true))
            {
                Assert.Equal("Chest", CatalogTranslations.TranslateMuscleGroupName("Pecho"));
                Assert.Equal("Biceps", CatalogTranslations.TranslateMuscleGroupName("Bíceps"));
                Assert.Equal("Custom Chest", CatalogTranslations.TranslateMuscleGroupName("Pecho", "Custom Chest"));
                Assert.Equal("United States", CatalogTranslations.TranslateCountryName("Estados Unidos"));
                Assert.Equal("Spain", CatalogTranslations.TranslateCountryName("España"));
            }

            using (LanguageHelper.BeginRequestScope("es", isExplicit: true))
            {
                Assert.Equal("Pecho", CatalogTranslations.TranslateMuscleGroupName("Pecho", "Chest"));
                Assert.Equal("Estados Unidos", CatalogTranslations.TranslateCountryName("Estados Unidos", "United States"));
            }
        }

        [Fact]
        public void AnthropometricCalculatorService_LocalizesBmiClassification()
        {
            var student = new Student { Weight = 70m, Height = 1.75m };
            var birthdate = new DateTime(1995, 1, 1);

            using (LanguageHelper.BeginRequestScope("es", isExplicit: true))
            {
                var metricsEs = AnthropometricCalculatorService.Calculate(student, birthdate);
                Assert.Equal("Normal", metricsEs.BmiClassification);
            }

            var overweightStudent = new Student { Weight = 85m, Height = 1.75m };
            using (LanguageHelper.BeginRequestScope("en", isExplicit: true))
            {
                var metricsEn = AnthropometricCalculatorService.Calculate(overweightStudent, birthdate);
                Assert.Equal("Overweight", metricsEn.BmiClassification);
            }
        }

        [Fact]
        public async Task UpdatePreferredLanguageHandler_NormalizesAndPersistsLanguage()
        {
            var mockUow = new Mock<IUnitOfWork>();
            var mockUsers = new Mock<IUsersRepository>();
            mockUow.Setup(u => u.Users).Returns(mockUsers.Object);

            var user = new User
            {
                Id = 42,
                FirstName = "Ana",
                LastName = "Lopez",
                UserName = "alopez",
                Email = "ana@example.com",
                Password = "hash",
                Birthdate = new DateTime(1992, 6, 10)
            };

            mockUsers.Setup(r => r.GetByIdAsync(42)).ReturnsAsync(user);
            mockUsers.Setup(r => r.UpdateAsync(user)).ReturnsAsync(true);

            var handler = new UpdatePreferredLanguageCommandHandler(mockUow.Object);
            var res = await handler.Handle(new UpdatePreferredLanguageCommand { UserId = 42, Language = "en-US" }, CancellationToken.None);

            Assert.True(res.IsSuccess);
            Assert.Equal("en", res.Data);
            Assert.Equal("en", user.PreferredLanguage);
            Assert.Equal("Preferred language updated.", res.Message);
        }
    }
}

