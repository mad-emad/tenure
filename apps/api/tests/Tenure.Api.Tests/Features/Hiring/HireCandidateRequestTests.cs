using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.People;

namespace Tenure.Api.Tests.Features.Hiring;

/// <summary>
/// "Hire" uses exactly the rules of adding an employee (HIRE-42). Hiring may not derive its
/// request from People's <see cref="PersonDetailsRequest"/> (API-07), so this keeps the two in
/// step: a person field or a limit added to one and not the other fails here.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class HireCandidateRequestTests
{
    [Fact]
    [Trait("Req", "HIRE-42")]
    public void Hire_request_has_every_person_field_with_the_same_validation()
    {
        var hire = typeof(HireCandidate.Request)
            .GetProperties()
            .ToDictionary(p => p.Name, StringComparer.Ordinal);
        foreach (var person in typeof(PersonDetailsRequest).GetProperties())
        {
            Assert.True(hire.TryGetValue(person.Name, out var copy), $"Hire lacks {person.Name}");
            Assert.Equal(person.PropertyType, copy.PropertyType);
            Assert.Equal(Rules(person), Rules(copy));
        }
    }

    [Theory]
    [Trait("Req", "PPL-02")]
    [InlineData("  ", null)]
    [InlineData(" lina@example.com ", "lina@example.com")]
    public void Hire_cleans_the_personal_email_like_adding_a_person(string given, string? kept)
    {
        var request = new HireCandidate.Request
        {
            Name = "Lina",
            WorkEmail = "lina.work@example.com",
            CompanyId = Guid.NewGuid(),
            JoiningDate = new DateOnly(2027, 1, 4),
            ShiftId = Guid.NewGuid(),
            PersonalEmail = given,
        };
        Assert.Equal(kept, request.PersonalEmail);
    }

    // Each validation attribute as its type and the values that set its limits.
    private static List<string> Rules(PropertyInfo property) =>
        [
            .. property
                .GetCustomAttributesData()
                .Where(a => a.AttributeType.IsAssignableTo(typeof(ValidationAttribute)))
                .Select(a =>
                    a.AttributeType.Name
                    + "("
                    + string.Join(", ", a.ConstructorArguments.Select(v => v.Value))
                    + string.Join(
                        ", ",
                        a.NamedArguments.Select(n => n.MemberName + "=" + n.TypedValue.Value)
                    )
                    + ")"
                )
                .Order(StringComparer.Ordinal),
        ];
}
