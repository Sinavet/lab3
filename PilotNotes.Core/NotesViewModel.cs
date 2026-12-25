using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace PilotNotes.Core;

public sealed class NotesViewModel : INotifyPropertyChanged
{
    private readonly INoteStore store;
    private List<Note> allNotes = [];
    private string draft = "", query = "", status = "";
    private Note? selectedNote;
    private bool isDirty;

    public NotesViewModel(INoteStore store)
    {
        this.store = store;
        AddCommand = new(Add, () => !string.IsNullOrWhiteSpace(Draft));
        DeleteCommand = new(Delete, () => SelectedNote is not null);
        SearchCommand = new(Search);
        ResetSearchCommand = new(ResetSearch);
        SaveCommand = new(Save);
        LoadCommand = new(Load, () => !IsDirty);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<Note> VisibleNotes { get; } = [];
    public RelayCommand AddCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand SearchCommand { get; }
    public RelayCommand ResetSearchCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand LoadCommand { get; }

    public string Draft
    {
        get => draft;
        set
        {
            if (Set(ref draft, value ?? ""))
                AddCommand.Refresh();
        }
    }

    public string Query
    {
        get => query;
        set => Set(ref query, value ?? "");
    }

    public Note? SelectedNote
    {
        get => selectedNote;
        set
        {
            if (Set(ref selectedNote, value))
                DeleteCommand.Refresh();
        }
    }

    public string Status
    {
        get => status;
        private set => Set(ref status, value);
    }

    public bool IsDirty
    {
        get => isDirty;
        private set
        {
            if (Set(ref isDirty, value))
            {
                Changed(nameof(SaveState));
                LoadCommand.Refresh();
            }
        }
    }

    public string CountText => $"Показано: {VisibleNotes.Count}. Всего: {allNotes.Count}";
    public string SaveState => IsDirty ? "Есть несохранённые изменения." : "Нет несохранённых изменений.";

    public void Add()
    {
        try
        {
            string text = NoteRules.CleanText(Draft);
            allNotes.Add(new Note { Id = NoteRules.NextId(allNotes), Text = text });
            Draft = "";
            IsDirty = true;
            RebuildVisible();
            Status = "Заметка добавлена.";
        }
        catch (Exception error) when (error is ArgumentException or OverflowException)
        {
            Status = error is OverflowException ? "Достигнут предел номеров заметок." : error.Message;
        }
    }

    public void Delete()
    {
        if (SelectedNote is not Note note || !allNotes.Remove(note))
            return;

        IsDirty = true;
        RebuildVisible();
        Status = "Заметка удалена.";
    }

    public void Search()
    {
        RebuildVisible();
        Status = "Поиск выполнен.";
    }

    public void ResetSearch()
    {
        Query = "";
        RebuildVisible();
        Status = "Поиск сброшен.";
    }

    private void RebuildVisible()
    {
        SelectedNote = null;
        VisibleNotes.Clear();
        foreach (Note note in NoteRules.Find(allNotes, Query))
            VisibleNotes.Add(note);

        Changed(nameof(CountText));
    }

    public void Save()
    {
        try
        {
            store.Save(allNotes);
            IsDirty = false;
            Status = "Журнал сохранён.";
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            Status = $"Не удалось сохранить журнал. {error.Message}";
        }
    }

    public void Load()
    {
        if (IsDirty)
            return;

        try
        {
            allNotes = store.Load();
            Draft = "";
            Query = "";
            RebuildVisible();
            Status = "Журнал загружен.";
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            Status = $"Не удалось загрузить журнал. {error.Message}";
        }
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string property = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        Changed(property);
        return true;
    }

    private void Changed(string property) => PropertyChanged?.Invoke(this, new(property));
}
