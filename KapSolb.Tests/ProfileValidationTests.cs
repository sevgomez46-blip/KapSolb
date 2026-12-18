
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using KapSolb.ViewModels;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class ProfileValidationTests
    {
        private static EditProfileViewModel CreateValidProfile()
        {
            return new EditProfileViewModel
            {
                FirstName = "Alex",
                MiddleName = "Vera",
                LastName = "Santiago",
                Address = "Purok 3, Sampaloc, Manila",
                Email = "resident@example.com",
                ContactNo = "09123456789",
                Birthdate = new DateTime(2000, 8, 19),
                Sex = "Male",
                BarangayHealthId = "01-0274"
            };
        }

        private static List<ValidationResult> Validate(object model)
        {
            var results = new List<ValidationResult>();

            Validator.TryValidateObject(
                model,
                new ValidationContext(model),
                results,
                true);

            return results;
        }

        [Test]
        public void ValidProfile_PassesValidation()
        {
            // Arrange
            var model = CreateValidProfile();

            // Act
            var errors = Validate(model);

            // Assert
            Assert.That(errors, Is.Empty);
        }

        [TestCase("")]
        [TestCase("invalid-email")]
        [TestCase("resident@")]
        public void InvalidEmail_FailsValidation(string email)
        {
            // Arrange
            var model = CreateValidProfile();
            model.Email = email;

            // Act
            var errors = Validate(model);

            // Assert
            Assert.That(errors.Any(e =>
                e.MemberNames.Contains(nameof(model.Email))),
                Is.True);
        }

        [TestCase("")]
        [TestCase("   ")]
        public void MissingFirstName_FailsValidation(string name)
        {
            // Arrange
            var model = CreateValidProfile();
            model.FirstName = name;

            // Act
            var errors = Validate(model);

            // Assert
            Assert.That(errors.Any(e =>
                e.MemberNames.Contains(nameof(model.FirstName))),
                Is.True);
        }

        [TestCase(50, true)]
        [TestCase(51, false)]
        public void FirstNameLength_ValidatesBoundary(
            int length, bool expectedValid)
        {
            // Arrange
            var model = CreateValidProfile();
            model.FirstName = new string('A', length);

            // Act
            var errors = Validate(model);
            bool isValid = !errors.Any(e =>
                e.MemberNames.Contains(nameof(model.FirstName)));

            // Assert
            Assert.That(isValid, Is.EqualTo(expectedValid));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void DeleteAccount_RequiresPassword(string password)
        {
            // Arrange
            var model = new DeleteAccountViewModel
            {
                Password = password
            };

            // Act
            var errors = Validate(model);

            // Assert
            Assert.That(errors.Any(e =>
                e.MemberNames.Contains(nameof(model.Password))),
                Is.True);
        }

        [Test]
        public void DeleteAccount_WithPassword_PassesRequiredValidation()
        {
            // Arrange
            var model = new DeleteAccountViewModel
            {
                Password = "SampleTestPassword123!"
            };

            // Act
            var errors = Validate(model);

            // Assert
            Assert.That(errors, Is.Empty);
        }
    }
}
