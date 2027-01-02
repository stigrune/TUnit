using Microsoft.CodeAnalysis;

namespace TUnit.ImpactAnalysis;

/// <summary>
/// Recognizes the configurations and migrations of Entity Framework Core, and the calls that find them by reflection. No code of the
/// repository has to name these types.
/// </summary>
internal static class EntityFrameworkCore
{
    internal static bool AppliesConfigurations(string owner, string name) =>
        owner == "Microsoft.EntityFrameworkCore.ModelBuilder" && name == "ApplyConfigurationsFromAssembly";

    /// <summary>
    /// Whether the member runs, lists or compares migrations. A call that only names their assembly counts too, because a library can
    /// run its migrations on the context.
    /// </summary>
    internal static bool UsesMigrations(string owner, string name) => owner switch
    {
        // The excluded methods only read the history table of the database.
        "Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions" =>
            (name.Contains("Migrat", StringComparison.Ordinal) || name == "HasPendingModelChanges") &&
            name is not ("GetAppliedMigrations" or "GetAppliedMigrationsAsync"),
        "Microsoft.EntityFrameworkCore.Migrations.IMigrator" or
            "Microsoft.EntityFrameworkCore.Migrations.Internal.Migrator" or
            "Microsoft.EntityFrameworkCore.Migrations.IMigrationsAssembly" or
            "Microsoft.EntityFrameworkCore.Migrations.Internal.MigrationsAssembly" or
            "Microsoft.EntityFrameworkCore.Migrations.MigrationsAssemblyExtensions" or
            "Microsoft.EntityFrameworkCore.Migrations.Design.IMigrationsScaffolder" or
            "Microsoft.EntityFrameworkCore.Migrations.Design.MigrationsScaffolder" => true,
        _ => NamesMigrationsAssembly(owner, name)
    };

    /// <summary>Whether the first argument of the member is the assembly of the migrations.</summary>
    internal static bool NamesMigrationsAssembly(string owner, string name) => owner switch
    {
        "Microsoft.EntityFrameworkCore.Infrastructure.RelationalDbContextOptionsBuilder" => name == "MigrationsAssembly",
        "Microsoft.EntityFrameworkCore.Migrations.IMigrationsAssembly" or
            "Microsoft.EntityFrameworkCore.Migrations.Internal.MigrationsAssembly" => name == "AddMigrations",
        _ => false
    };

    internal static bool ConfiguresEntity(INamedTypeSymbol type) =>
        type.AllInterfaces.Any(contract => Reachability.IsNamed(contract, "Microsoft.EntityFrameworkCore.IEntityTypeConfiguration"));

    /// <summary>
    /// Whether Entity Framework creates the type when it runs or lists migrations. An abstract one counts, because a compiled library
    /// can derive from it.
    /// </summary>
    internal static bool IsMigration(INamedTypeSymbol type) => type.TypeKind == TypeKind.Class &&
        Reachability.Bases(type).Any(current => Reachability.IsNamed(current, "Microsoft.EntityFrameworkCore.Migrations.Migration") ||
            Reachability.IsNamed(current, "Microsoft.EntityFrameworkCore.Infrastructure.ModelSnapshot"));
}
