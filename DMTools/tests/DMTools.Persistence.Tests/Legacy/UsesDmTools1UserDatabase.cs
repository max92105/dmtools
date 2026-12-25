using DMTools.TestKit.Databases;

namespace DMTools.Persistence.Tests.Legacy;

/// <summary>The tests that read the <see cref="DmTools1UserDatabase"/>, made once for all of them.</summary>
[CollectionDefinition(Name)]
public sealed class UsesDmTools1UserDatabase : ICollectionFixture<DmTools1UserDatabase>
{
    public const string Name = "DM Tools 1.x user database";
}
