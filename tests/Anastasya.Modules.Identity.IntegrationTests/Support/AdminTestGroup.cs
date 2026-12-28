namespace Anastasya.Modules.Identity.IntegrationTests.Support;

// Tests that change who is admin affect each other, so these classes run one after another
[CollectionDefinition(Name)]
public sealed class AdminTestGroup
{
    public const string Name = "Admins";
}
