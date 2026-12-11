using Testcontainers.MsSql;

namespace BuildingBlocks.Tests.Containers;

public static class MsSqlContainerFactory
{
    public static MsSqlContainer CreateContainer() =>
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest")
            .WithPassword(MsSqlBuilder.DefaultPassword)
            .Build();
}
