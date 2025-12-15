using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using System;
using System.Linq;
using Avalonia.Markup.Xaml;
using ChatClient.ViewModels;
using ChatClient.Views;
using ChatClient.Services;
using ChatCore;
using ChatClient.Networking;

namespace ChatClient;

public class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            DisableAvaloniaDataAnnotationValidation();

            var messenger = new CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger();

            var networkClient = new TcpNetworkClient();
            networkClient.Connect("127.0.0.1", 8888);

            var authRepository = new Repositories.AuthRepository(networkClient);
            var authService = new AuthService(messenger, authRepository);
            var contactRepository = new Repositories.ContactRepository(networkClient);
            var contactService = new ContactService(contactRepository);
            var messageRepository = new Repositories.MessageRepository(networkClient);
            var messageService = new MessageService(messageRepository);
            var updateRepository = new Repositories.UpdateRepository(networkClient);
            var messageListenerService = new MessageListenerService(updateRepository);

            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(authService, contactService, messageService, messageListenerService),
            };

            desktop.Exit += (_, _) =>
            {
                networkClient.Close();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}