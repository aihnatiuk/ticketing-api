using BuildingBlocks.Contracts;

namespace Notification.Contracts;

public interface INotificationModule : IModule
{
    const string Name = "notification";

    static string IModule.ModuleName => Name;
}
