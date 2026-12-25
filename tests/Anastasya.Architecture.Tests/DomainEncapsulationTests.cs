using System.Reflection;
using System.Runtime.CompilerServices;

namespace Anastasya.Architecture.Tests;

// State may change only through methods, where the business rules are
public class DomainEncapsulationTests
{
    public static TheoryData<string> DomainAssemblies => new(
        Directory.EnumerateFiles(AppContext.BaseDirectory, "Anastasya.*.Domain.dll")
            .Select(path => Path.GetFileNameWithoutExtension(path)));

    [Theory]
    [MemberData(nameof(DomainAssemblies))]
    public void DomainTypes_HaveNoPublicSetters(string assemblyName)
    {
        var types = Assembly.Load(assemblyName).GetExportedTypes();
        Assert.NotEmpty(types);

        var offenders = types
            .SelectMany(t => t.GetProperties(
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(p => p.SetMethod is { IsPublic: true } setter && !IsInitOnly(setter))
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}")
            .ToList();

        Assert.True(offenders.Count == 0, $"Public setters: {string.Join(", ", offenders)}");
    }

    private static bool IsInitOnly(MethodInfo setter) =>
        setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));
}
