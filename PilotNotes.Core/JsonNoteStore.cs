using System.Text.Json;

namespace PilotNotes.Core;

public interface INoteStore
{
    List<Note> Load();
    void Save(List<Note> notes);
}

public sealed class JsonNoteStore(string path) : INoteStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public List<Note> Load()
    {
        try
        {
            using var source = File.OpenRead(path);
            return NoteRules.ValidateCopy(JsonSerializer.Deserialize<List<Note>>(source, Options));
        }
        catch (FileNotFoundException)
        {
            return [];
        }
        catch (DirectoryNotFoundException)
        {
            return [];
        }
    }

    public void Save(List<Note> notes)
    {
        List<Note> copy = NoteRules.ValidateCopy(notes);
        string destination = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

        string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                JsonSerializer.Serialize(stream, copy, Options);

            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
