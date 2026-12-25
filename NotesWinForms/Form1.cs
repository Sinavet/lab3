using System.Text.Json;
using PilotNotes.Core;

namespace NotesWinForms;

public sealed partial class Form1 : Form
{
    private readonly INoteStore store;
    private List<Note> allNotes = [];
    private bool isDirty;

    public Form1(INoteStore store)
    {
        this.store = store;
        InitializeComponent();
        BindingContext = new BindingContext();
        lstNotes.DisplayMember = nameof(Note.Text);
        Shown += LoadClicked;
        RefreshButtons();
    }

    private void AddClicked(object? sender, EventArgs e)
    {
        try
        {
            string text = NoteRules.CleanText(txtDraft.Text);
            allNotes.Add(new Note { Id = NoteRules.NextId(allNotes), Text = text });
            txtDraft.Clear();
            isDirty = true;
            RenderNotes();
            lblStatus.Text = "Заметка добавлена.";
        }
        catch (Exception error) when (error is ArgumentException or OverflowException)
        {
            lblStatus.Text = error is OverflowException ? "Достигнут предел номеров заметок." : error.Message;
        }
    }

    private void DeleteClicked(object? sender, EventArgs e)
    {
        if (lstNotes.SelectedItem is not Note note || !allNotes.Remove(note))
            return;

        isDirty = true;
        RenderNotes();
        lblStatus.Text = "Заметка удалена.";
    }

    private void SearchClicked(object? sender, EventArgs e)
    {
        RenderNotes();
        lblStatus.Text = "Поиск выполнен.";
    }

    private void ResetClicked(object? sender, EventArgs e)
    {
        txtQuery.Clear();
        RenderNotes();
        lblStatus.Text = "Поиск сброшен.";
    }

    private void SaveClicked(object? sender, EventArgs e)
    {
        try
        {
            store.Save(allNotes);
            isDirty = false;
            lblStatus.Text = "Журнал сохранён.";
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            lblStatus.Text = $"Не удалось сохранить журнал. {error.Message}";
        }
        RefreshButtons();
    }

    private void LoadClicked(object? sender, EventArgs e)
    {
        if (isDirty)
            return;

        try
        {
            allNotes = store.Load();
            txtDraft.Clear();
            txtQuery.Clear();
            RenderNotes();
            lblStatus.Text = "Журнал загружен.";
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            lblStatus.Text = $"Не удалось загрузить журнал. {error.Message}";
        }
    }

    private void RenderNotes()
    {
        List<Note> notes = NoteRules.Find(allNotes, txtQuery.Text);
        lstNotes.DataSource = notes;
        lstNotes.ClearSelected();
        lblCount.Text = $"Показано: {notes.Count}. Всего: {allNotes.Count}";
        RefreshButtons();
    }

    private void InputChanged(object? sender, EventArgs e) => RefreshButtons();

    private void RefreshButtons()
    {
        btnAdd.Enabled = !string.IsNullOrWhiteSpace(txtDraft.Text);
        btnDelete.Enabled = lstNotes.SelectedItem is Note;
        btnLoad.Enabled = !isDirty;
        lblSaveState.Text = isDirty ? "Есть несохранённые изменения." : "Нет несохранённых изменений.";
    }
}
