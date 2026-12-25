using System.Text.Json;
using PilotNotes.Core;

namespace Checks;

internal static class Program
{
    private static readonly string Fixtures = Path.Combine(AppContext.BaseDirectory, "Данные");
    private static int passed;
    private static int failed;

    private static int Main()
    {
        string directory = Directory.CreateTempSubdirectory("PilotNotesChecks-").FullName;
        try
        {
            var file = new JsonNoteStore(Path.Combine(directory, "notes.json"));
            Check("Отсутствующий файл даёт пустой журнал", () => Require(file.Load().Count == 0));
            Check("Пустая строка и пробелы отклоняются", () =>
            {
                Reject<ArgumentException>(() => NoteRules.CleanText(""));
                Reject<ArgumentException>(() => NoteRules.CleanText("   "));
            });
            Check("Trim удаляет пробелы только по краям", () =>
                Require(NoteRules.CleanText("  Учебный овал  ") == "Учебный овал"));
            Check("Id зависит от максимума, а не от индекса", () =>
            {
                Require(NoteRules.NextId([]) == 1);
                Require(NoteRules.NextId([new Note { Id = 9 }, new Note { Id = 3 }]) == 10);
            });
            Check("Учебный журнал и буквальный поиск", () =>
            {
                var notes = Fixture("Журнал.json").Load();
                Require(NoteRules.Find(notes, " ОВАЛ ").Select(n => n.Id).SequenceEqual(new long[] { 1, 3 }));
                Require(NoteRules.Find(notes, "давление").Single().Id == 2);
                Require(NoteRules.Find(notes, ".*").Count == 0 && notes.Count == 3);
            });
            Check("Пустая и неверные учебные копии", () =>
            {
                Require(Fixture("Пустой журнал.json").Load().Count == 0);
                Reject<InvalidDataException>(() => Fixture("Повтор Id.json").Load());
                Reject<InvalidDataException>(() => Fixture("Пустой текст.json").Load());
                Reject<JsonException>(() => Fixture("Повреждённая копия.json").Load());
                Reject<InvalidDataException>(() => NoteRules.ValidateCopy(null));
                Reject<InvalidDataException>(() => NoteRules.ValidateCopy([new Note { Id = 0, Text = "А" }]));
            });
            Check("Проверенная копия независима", () =>
            {
                var notes = Fixture("Журнал.json").Load();
                var copy = NoteRules.ValidateCopy(notes);
                copy[0].Text = "Другое значение";
                Require(notes[0].Text != copy[0].Text);
            });
            Check("Уведомления ввода, команды и коллекции", () =>
            {
                var vm = new NotesViewModel(file);
                var properties = new List<string?>();
                int refreshes = 0, changes = 0;
                vm.PropertyChanged += (_, e) => properties.Add(e.PropertyName);
                vm.AddCommand.CanExecuteChanged += (_, _) => refreshes++;
                vm.VisibleNotes.CollectionChanged += (_, _) => changes++;
                Require(!vm.AddCommand.CanExecute(null));
                vm.Draft = "   ";
                vm.Add();
                Require(vm.VisibleNotes.Count == 0);
                vm.Draft = "  Учебный овал  ";
                Require(vm.AddCommand.CanExecute(null));
                vm.AddCommand.Execute(null);
                Require(vm.VisibleNotes.Single().Text == "Учебный овал" && vm.Draft == "");
                Require(refreshes > 0 && changes > 0 && !vm.AddCommand.CanExecute(null));
                Require(properties.Contains("Draft") && properties.Contains("CountText") && properties.Contains("SaveState"));
            });
            Check("Сохранение под фильтром и повторная загрузка", () =>
            {
                var vm = new NotesViewModel(file);
                foreach (var note in Fixture("Журнал.json").Load())
                {
                    vm.Draft = note.Text;
                    vm.Add();
                }
                vm.Query = "ОВАЛ";
                vm.SearchCommand.Execute(null);
                Require(vm.CountText == "Показано: 2. Всего: 3" && !vm.LoadCommand.CanExecute(null));
                vm.Load();
                Require(vm.IsDirty && vm.VisibleNotes.Count == 2);
                vm.SaveCommand.Execute(null);
                Require(!vm.IsDirty && file.Load().Count == 3);
                var reopened = new NotesViewModel(file) { Draft = "Черновик", Query = "Спринт" };
                reopened.LoadCommand.Execute(null);
                reopened.LoadCommand.Execute(null);
                Require(reopened.VisibleNotes.Count == 3 && reopened.Draft == "" && reopened.Query == "");
            });
            Check("После поиска удаляется выбранный Id", () =>
            {
                var vm = new NotesViewModel(Fixture("Журнал.json"));
                vm.Load();
                vm.Query = "овал";
                vm.Search();
                vm.SelectedNote = vm.VisibleNotes[1];
                vm.DeleteCommand.Execute(null);
                vm.ResetSearchCommand.Execute(null);
                Require(vm.VisibleNotes.Select(n => n.Id).SequenceEqual(new long[] { 1, 2 }));
                Require(vm.SelectedNote is null && !vm.DeleteCommand.CanExecute(null));
                vm.Delete();
                Require(vm.VisibleNotes.Count == 2);
            });
            Check("У двух одинаковых текстов разные Id", () =>
            {
                var vm = new NotesViewModel(file);
                vm.Draft = "Повтор";
                vm.Add();
                vm.Draft = "Повтор";
                vm.Add();
                long keep = vm.VisibleNotes[0].Id;
                Require(vm.VisibleNotes[1].Id != keep);
                vm.SelectedNote = vm.VisibleNotes[1];
                vm.Delete();
                Require(vm.VisibleNotes.Single().Id == keep);
            });
            Check("Ошибка чтения сохраняет старое представление", () =>
            {
                var store = new FaultStore();
                var vm = new NotesViewModel(store);
                vm.Load();
                var previous = vm.VisibleNotes.Single();
                store.FailRead = true;
                vm.Load();
                Require(vm.VisibleNotes.Single() == previous && vm.Status.Contains("Не удалось"));
            });
            Check("Ошибка записи не сбрасывает признак изменений", () =>
            {
                var vm = new NotesViewModel(new FaultStore());
                vm.Draft = "Новая";
                vm.Add();
                vm.Save();
                Require(vm.IsDirty && !vm.LoadCommand.CanExecute(null));
                Require(vm.VisibleNotes.Count == 1 && vm.Status.Contains("Не удалось"));
            });
            Check("Пустое сохранение и отказ перезаписи неверным списком", () =>
            {
                file.Save([]);
                Require(file.Load().Count == 0);
                Reject<InvalidDataException>(() => file.Save([new Note()]));
                Require(file.Load().Count == 0);
            });

            Console.WriteLine($"Пройдено: {passed}. Ошибок: {failed}.");
            return failed == 0 ? 0 : 1;
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static JsonNoteStore Fixture(string name) => new(Path.Combine(Fixtures, name));

    private static void Check(string name, Action test)
    {
        try
        {
            test();
            passed++;
            Console.WriteLine($"[OK] {name}");
        }
        catch (Exception error)
        {
            failed++;
            Console.WriteLine($"[ОШИБКА] {name}. {error.Message}");
        }
    }

    private static void Require(bool value)
    {
        if (!value) throw new InvalidOperationException("Результат отличается от ожидаемого.");
    }

    private static void Reject<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Ожидалось исключение {typeof(T).Name}.");
    }

    private sealed class FaultStore : INoteStore
    {
        public bool FailRead { get; set; }
        public List<Note> Load() => FailRead
            ? throw new IOException("Проверочный отказ чтения.")
            : [new Note { Id = 1, Text = "Исходная" }];
        public void Save(List<Note> notes) => throw new IOException("Проверочный отказ записи.");
    }
}
