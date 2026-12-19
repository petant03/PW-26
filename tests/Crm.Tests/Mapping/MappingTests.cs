using System.Reflection;
using Crm.Entities;
using Crm.Mapping;
using Crm.Models;

namespace Crm.Tests.Mapping;

/// <summary>Verifica per ogni coppia entità/modello che nessun campo scalare venga dimenticato nel mapping.</summary>
public class MappingTests
{
    public static IEnumerable<object[]> Pairs()
    {
        foreach (var entityType in typeof(BaseIdEntity).Assembly.GetTypes()
                     .Where(t => t.IsClass && t != typeof(BaseIdEntity) && typeof(BaseIdEntity).IsAssignableFrom(t)))
            yield return [entityType.Name];
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void RoundTrip_PreservesAllScalarProperties(string name)
    {
        var entityType = typeof(BaseIdEntity).Assembly.GetType($"Crm.Entities.{name}")!;
        var modelType = typeof(BaseIdModel).Assembly.GetType($"Crm.Models.{name}Model")!;
        var mapping = typeof(CustomerMapping).Assembly.GetType($"Crm.Mapping.{name}Mapping")!;

        var entity = Activator.CreateInstance(entityType)!;
        var seed = 1;
        foreach (var p in ScalarProperties(entityType))
            p.SetValue(entity, SampleValue(p.PropertyType, seed++));

        var model = mapping.GetMethod("ToModel")!.Invoke(null, [entity])!;
        var back = mapping.GetMethod("ToEntity")!.Invoke(null, [model])!;

        foreach (var p in ScalarProperties(modelType))
            Assert.Equal(entityType.GetProperty(p.Name)!.GetValue(entity), p.GetValue(model));

        // ToEntity restores everything except the audit fields
        foreach (var p in ScalarProperties(entityType).Where(p => p.Name is not ("CreatedUtc" or "UpdatedUtc")))
            Assert.Equal(p.GetValue(entity), p.GetValue(back));
    }

    [Fact]
    public void Every_Entity_HasAModelWithSameScalarProperties()
    {
        foreach (var entityType in typeof(BaseIdEntity).Assembly.GetTypes().Where(t => typeof(BaseIdEntity).IsAssignableFrom(t) && t != typeof(BaseIdEntity)))
        {
            var modelType = typeof(BaseIdModel).Assembly.GetType($"Crm.Models.{entityType.Name}Model");
            Assert.NotNull(modelType);
            Assert.Equal(
                ScalarProperties(entityType).Select(p => p.Name).Order(),
                ScalarProperties(modelType!).Select(p => p.Name).Order());
        }
    }

    private static IEnumerable<PropertyInfo> ScalarProperties(Type type) =>
        type.GetProperties().Where(p => p.CanWrite && IsScalar(p.PropertyType));

    private static bool IsScalar(Type t)
    {
        t = Nullable.GetUnderlyingType(t) ?? t;
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal)
               || t == typeof(DateOnly) || t == typeof(TimeOnly) || t == typeof(DateTimeOffset);
    }

    private static object SampleValue(Type type, int seed)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(string)) return $"text-{seed}";
        if (type == typeof(bool)) return true;
        if (type == typeof(int)) return seed + 100;
        if (type == typeof(decimal)) return seed + 0.5m;
        if (type == typeof(DateOnly)) return new DateOnly(2026, 1, 1).AddDays(seed);
        if (type == typeof(TimeOnly)) return new TimeOnly(8, 0).AddMinutes(seed);
        if (type == typeof(DateTimeOffset)) return new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddHours(seed);
        if (type.IsEnum) return Enum.GetValues(type).GetValue(Enum.GetValues(type).Length - 1)!;
        throw new NotSupportedException(type.Name);
    }
}
