using Testcontainers.RabbitMq;

namespace BuildingBlocks.Tests.Containers;

public static class RabbitMqContainerFactory
{
    public const string UserName = "test";
    public const string Password = "test";

    public static RabbitMqContainer CreateContainer() =>
        new RabbitMqBuilder("rabbitmq:4-management")
            .WithUsername(UserName)
            .WithPassword(Password)
            .Build();
}
