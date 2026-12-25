using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PilotNotes.Core;

namespace NotesAvalonia;

public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PilotNotes.Avalonia", "notes.json");
            var notes = new NotesViewModel(new JsonNoteStore(path));
            notes.Load();
            desktop.MainWindow = new MainWindow
            {
                DataContext = notes
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
