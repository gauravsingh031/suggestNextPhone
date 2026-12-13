using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class DtoValidationMetadataTests
{
    /// <summary>
    /// ASP.NET Core throws InvalidOperationException (HTTP 500) for every request binding a record whose
    /// validation attributes sit on the generated property instead of the constructor parameter
    /// (i.e. written as [property: Range(...)]). Attributes must be on the parameter.
    /// </summary>
    [Fact]
    public void RecordDtosPutValidationAttributesOnConstructorParametersNotProperties()
    {
        var offenders = typeof(SmartphoneSearchRequest).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(SmartphoneSearchRequest).Namespace)
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetCustomAttributes<ValidationAttribute>().Any())
                .Select(p => $"{t.Name}.{p.Name}"))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void ValidationAttributesAreStillPresentOnParameters()
    {
        var ctor = typeof(RecommendationSearchRequest).GetConstructors().Single();
        Assert.Contains(ctor.GetParameters(), p => p.Name == "SoftwareWeight" && p.GetCustomAttributes<RangeAttribute>().Any());
    }
}
