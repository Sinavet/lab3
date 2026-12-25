using PilotNotes.Core;

namespace NotesWinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PilotNotes.WinForms", "notes.json");
        Application.Run(new Form1(new JsonNoteStore(path)));
    }
}
