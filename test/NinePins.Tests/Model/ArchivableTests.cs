using NinePins.Contracts;

namespace NinePins.Tests.Model;

public class ArchivableTests
{
    private static readonly DateTime First = new(2026, 11, 9, 20, 0, 0, DateTimeKind.Utc);

    public static TheoryData<string> Kinds => ["Player", "Team", "Club"];

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Archive_Active_ArchivedAtSet(string kind)
    {
        var entry = Create(kind);
        Assert.False(entry.IsArchived);

        entry.Archive(First);

        Assert.True(entry.IsArchived);
        Assert.Equal(First, entry.ArchivedAt);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Archive_AlreadyArchived_KeepsFirstTime(string kind)
    {
        var entry = Create(kind);
        entry.Archive(First);

        entry.Archive(First.AddDays(3));

        Assert.Equal(First, entry.ArchivedAt);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Archive_LocalTime_Throws(string kind)
    {
        var entry = Create(kind);

        Assert.Throws<ArgumentException>(() => entry.Archive(new DateTime(2026, 11, 9, 20, 0, 0, DateTimeKind.Local)));
        Assert.False(entry.IsArchived);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Restore_Archived_Active(string kind)
    {
        var entry = Create(kind);
        entry.Archive(First);

        entry.Restore();

        Assert.False(entry.IsArchived);
        Assert.Null(entry.ArchivedAt);
    }

    private static IArchivable Create(string kind) => kind switch
    {
        "Player" => TestData.Player(),
        "Team" => TestData.Team(),
        _ => TestData.Club(),
    };
}
