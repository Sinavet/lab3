namespace NotesWinForms;

partial class Form1
{
    private readonly TextBox txtDraft = new() { Name = nameof(txtDraft), PlaceholderText = "Новая заметка", Dock = DockStyle.Fill };
    private readonly TextBox txtQuery = new() { Name = nameof(txtQuery), PlaceholderText = "Поиск по тексту", Dock = DockStyle.Fill };
    private readonly ListBox lstNotes = new() { Name = nameof(lstNotes), Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
    private readonly Button btnAdd = new() { Name = nameof(btnAdd), Text = "Добавить", AutoSize = true };
    private readonly Button btnDelete = new() { Name = nameof(btnDelete), Text = "Удалить", AutoSize = true };
    private readonly Button btnSearch = new() { Name = nameof(btnSearch), Text = "Найти", AutoSize = true };
    private readonly Button btnReset = new() { Name = nameof(btnReset), Text = "Сбросить", AutoSize = true };
    private readonly Button btnSave = new() { Name = nameof(btnSave), Text = "Сохранить", AutoSize = true };
    private readonly Button btnLoad = new() { Name = nameof(btnLoad), Text = "Загрузить", AutoSize = true };
    private readonly Label lblCount = new() { Name = nameof(lblCount), AutoSize = true, Text = "Показано: 0. Всего: 0." };
    private readonly Label lblSaveState = new() { Name = nameof(lblSaveState), AutoSize = true };
    private readonly Label lblStatus = new() { Name = nameof(lblStatus), AutoSize = true, MaximumSize = new(450, 0) };

    private void InitializeComponent()
    {
        Text = "Заметки пилота";
        ClientSize = new Size(660, 430);
        MinimumSize = new Size(480, 320);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            Padding = new(16)
        };
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        for (int row = 0; row < layout.RowCount; row++)
            layout.RowStyles.Add(row == 2 ? new(SizeType.Percent, 100) : new(SizeType.AutoSize));

        var draftRow = CreateInputRow(txtDraft, btnAdd);
        var searchRow = CreateInputRow(txtQuery, btnSearch, btnReset);
        var commands = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        commands.Controls.AddRange([btnDelete, btnSave, btnLoad]);
        layout.Controls.Add(draftRow, 0, 0);
        layout.Controls.Add(searchRow, 0, 1);
        layout.Controls.Add(lstNotes, 0, 2);
        layout.Controls.Add(commands, 0, 3);
        layout.Controls.Add(lblCount, 0, 4);
        layout.Controls.Add(lblSaveState, 0, 5);
        layout.Controls.Add(lblStatus, 0, 6);
        Controls.Add(layout);

        btnAdd.Click += AddClicked;
        btnDelete.Click += DeleteClicked;
        btnSearch.Click += SearchClicked;
        btnReset.Click += ResetClicked;
        btnSave.Click += SaveClicked;
        btnLoad.Click += LoadClicked;
        txtDraft.TextChanged += InputChanged;
        lstNotes.SelectedIndexChanged += InputChanged;
    }

    private static TableLayoutPanel CreateInputRow(TextBox input, params Button[] buttons)
    {
        var row = new TableLayoutPanel { ColumnCount = 1 + buttons.Length, RowCount = 1, Dock = DockStyle.Fill, AutoSize = true };
        row.ColumnStyles.Add(new(SizeType.Percent, 100));
        row.Controls.Add(input, 0, 0);
        for (int i = 0; i < buttons.Length; i++)
        {
            row.ColumnStyles.Add(new(SizeType.AutoSize));
            row.Controls.Add(buttons[i], i + 1, 0);
        }
        return row;
    }
}
