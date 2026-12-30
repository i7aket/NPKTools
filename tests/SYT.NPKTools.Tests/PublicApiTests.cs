using System.Reflection;
using AwesomeAssertions;
using Xunit;

namespace SYT.NPKTools.Tests;

/// <summary>
/// Rules for what is public. A break of what was released is found by the package validation in <c>dotnet pack</c>;
/// these are about what is added, which nothing else looks at and which stays until 2.0.
/// </summary>
public class PublicApiTests
{
    private const BindingFlags Everything =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Type[] Public = typeof(NpkTools).Assembly.GetExportedTypes();

    /// <summary>
    /// A type that others may derive from can hardly be changed afterwards, and unsealing one later breaks nobody.
    /// </summary>
    /// <remarks>
    /// The copy constructor of an abstract record does not count: the compiler insists that it is protected, and it
    /// takes an instance that somebody outside cannot have made.
    /// </remarks>
    [Fact]
    [Trait("Category", "Unit")]
    public void PublicTypes_CannotBeDerivedFrom()
    {
        IEnumerable<string> open = Public
            .Where(type => type.IsClass && !type.IsSealed)
            .Where(type => type.GetConstructors(Everything & ~BindingFlags.Static)
                .Any(c => IsVisible(c) && !c.GetParameters().Select(p => p.ParameterType).SequenceEqual([type])))
            .Select(type => type.Name);

        open.Should().BeEmpty();
    }

    /// <summary>
    /// WaterLiters, GramsPerLiter, and never MilliequivalentsPerLitre beside them.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void PublicNames_SpellLiterOneWay()
    {
        IEnumerable<string> names = Public.SelectMany(type => type.GetMembers(Everything).Where(IsVisible)
            .SelectMany(member => (member as MethodBase)?.GetParameters().Select(p => $"{type.Name}.{member.Name}({p.Name})")
                .Append($"{type.Name}.{member.Name}") ?? [$"{type.Name}.{member.Name}"]));

        names.Where(name => name.Contains("litre", StringComparison.OrdinalIgnoreCase)).Should().BeEmpty();
    }

    private static bool IsVisible(MemberInfo member) => member switch
    {
        MethodBase method => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly,
        FieldInfo field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly,
        PropertyInfo property => property.GetAccessors(true).Any(IsVisible),
        _ => false,
    };
}
