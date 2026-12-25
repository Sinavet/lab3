namespace PilotNotes.Core;

public static class NoteRules
{
    public static string CleanText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Введите текст заметки.");

        return text.Trim();
    }

    public static long NextId(IEnumerable<Note> notes) =>
        checked(notes.Select(note => note.Id).DefaultIfEmpty().Max() + 1);

    public static List<Note> Find(IEnumerable<Note> notes, string? query)
    {
        string text = query?.Trim() ?? "";
        return notes.Where(note => note.Text.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public static List<Note> ValidateCopy(IEnumerable<Note>? notes)
    {
        if (notes is null)
            throw new InvalidDataException("Пустой документ журнала.");

        var copy = new List<Note>();
        var ids = new HashSet<long>();
        foreach (Note note in notes)
        {
            if (note is null || note.Id <= 0 || !ids.Add(note.Id) || string.IsNullOrWhiteSpace(note.Text))
                throw new InvalidDataException("В журнале есть недопустимая заметка или повторяющийся номер.");

            copy.Add(new Note { Id = note.Id, Text = note.Text.Trim() });
        }
        return copy;
    }
}
