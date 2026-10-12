using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NHibernate.Proxy;

namespace NinePins.Tests.Model;

public class EntityTests
{
    public static TheoryData<Type> EntityTypes()
    {
        var types = typeof(Entity).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Entity)))
            .OrderBy(t => t.Name);
        return [.. types];
    }

    [Fact]
    public void Constructor_TwoEntities_DifferentIds()
    {
        var first = TestData.Association();
        var second = TestData.Association();

        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equals_SameId_Equal()
    {
        var club = TestData.Club();
        var copy = new ClubWithId(club.Id);

        Assert.Equal<Entity>(club, copy);
        Assert.Equal(club.GetHashCode(), copy.GetHashCode());
    }

    [Theory]
    [MemberData(nameof(EntityTypes))]
    public void EntityType_ValidateForNHibernateProxies_NoErrors(Type type)
    {
        var errors = new DynProxyTypeValidator().ValidateType(type);

        Assert.True(errors is null || errors.Count == 0, string.Join(Environment.NewLine, errors ?? []));
    }

    [Theory]
    [MemberData(nameof(EntityTypes))]
    public void EntityType_NHibernateRequirements_NotSealedWithProtectedParameterlessConstructor(Type type)
    {
        var constructor = type.GetConstructor(
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, Type.EmptyTypes);

        Assert.False(type.IsSealed);
        Assert.NotNull(constructor);
        Assert.True(constructor.IsFamily, "the parameterless constructor is protected");
    }

    [Fact]
    public void DomainValidationException_WithArguments_MessageContainsErrorAndArguments()
    {
        var exception = new DomainValidationException(ValidationError.NameTooLong, 80);

        Assert.Equal(ValidationError.NameTooLong, exception.Error);
        Assert.Equal([80], exception.Arguments);
        Assert.Contains("NameTooLong", exception.Message);
        Assert.Contains("80", exception.Message);
    }

    private sealed class ClubWithId : Club
    {
        public ClubWithId(Guid id)
        {
            Id = id;
        }
    }
}
