using System.Drawing.Drawing2D;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace YMH219_Translator;

public partial class Form1 : Form
{
    private static readonly LanguageOption[] Languages =
    [
        new("Türkçe", "tr"), new("English", "en"), new("Deutsch", "de"),
        new("Français", "fr"), new("Español", "es"), new("Italiano", "it"),
        new("العربية", "ar"), new("Русский", "ru"), new("日本語", "ja"),
        new("Português", "pt"), new("Nederlands", "nl"), new("中文", "zh-CN")
    ];

    private readonly TranslationService _service;
    private readonly List<HistoryEntry> _recent = [];
    private ComboBox _sourceLanguage = null!, _targetLanguage = null!;
    private TextBox _sourceText = null!, _resultText = null!;
    private Label _sourceCount = null!, _statusText = null!, _statusDot = null!;
    private ListBox _historyList = null!;
    private Button _translate = null!, _copy = null!;
    private CancellationTokenSource? _requestCancellation;
    private bool _isTranslating;

    public Form1() : this(new TranslationService()) { }

    public Form1(TranslationService service)
    {
        _service = service;
        InitializeComponent();
        BuildInterface();
        FormClosing += (_, _) =>
        {
            _requestCancellation?.Cancel();
            _requestCancellation?.Dispose();
            _service.Dispose();
        };
    }

    private void BuildInterface()
    {
        Text = "Lingo — Çeviri Masası";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(980, 680);
        ClientSize = new Size(1280, 820);
        BackColor = Color.FromArgb(241, 244, 248);
        Font = new Font("Segoe UI", 9.5f);
        KeyPreview = true;
        KeyDown += async (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await TranslateAsync(); }
            if (e.Control && e.KeyCode == Keys.L) { e.SuppressKeyPress = true; ClearTranslation(); }
        };

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 276));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);
        BuildSidebar(root);
        BuildWorkspace(root);
    }

    private void BuildSidebar(TableLayoutPanel root)
    {
        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(22, 37, 56), Padding = new Padding(22, 24, 18, 20) };
        root.Controls.Add(sidebar, 0, 0);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.Transparent };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        sidebar.Controls.Add(layout);

        var brand = new Panel { Dock = DockStyle.Fill };
        var mark = new Label { Text = "L", Location = new Point(0, 4), Size = new Size(43, 43), BackColor = Color.FromArgb(75, 161, 216), ForeColor = Color.White, Font = new Font("Segoe UI", 22, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
        brand.Controls.Add(mark);
        brand.Controls.Add(new Label { Text = "lingo", Location = new Point(54, 2), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 21, FontStyle.Bold) });
        brand.Controls.Add(new Label { Text = "ÇEVİRİ MASASI", Location = new Point(57, 39), AutoSize = true, ForeColor = Color.FromArgb(155, 179, 199), Font = new Font("Segoe UI", 7.5f, FontStyle.Bold) });
        layout.Controls.Add(brand, 0, 0);

        var intro = new Label { Text = "Her dilde yeni bir\nşey söyle.", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(223, 232, 238), Font = new Font("Segoe UI", 13, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        layout.Controls.Add(intro, 0, 1);
        layout.Controls.Add(new Label { Text = "SON ÇEVİRİLER", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(139, 163, 184), Font = new Font("Segoe UI", 8, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft }, 0, 2);

        _historyList = new ListBox { Dock = DockStyle.Fill, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 76, BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(22, 37, 56), ForeColor = Color.White, IntegralHeight = false, HorizontalScrollbar = false, AccessibleName = "Son çeviriler" };
        _historyList.DrawItem += DrawHistoryItem;
        _historyList.SelectedIndexChanged += (_, _) => LoadHistorySelection();
        layout.Controls.Add(_historyList, 0, 3);

        var foot = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 7, 0, 0) };
        foot.Controls.Add(new Label { Text = "●  İnternet bağlantısı gerekli", Dock = DockStyle.Top, Height = 22, ForeColor = Color.FromArgb(125, 212, 182), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
        foot.Controls.Add(new Label { Text = "Çeviri metinleri bu oturumda tutulur.", Dock = DockStyle.Bottom, Height = 20, ForeColor = Color.FromArgb(151, 170, 187), Font = new Font("Segoe UI", 7.5f) });
        layout.Controls.Add(foot, 0, 4);
    }

    private void BuildWorkspace(TableLayoutPanel root)
    {
        var area = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32, 25, 32, 20), BackColor = Color.FromArgb(241, 244, 248) };
        root.Controls.Add(area, 1, 0);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        area.Controls.Add(layout);

        var heading = new Panel { Dock = DockStyle.Fill };
        heading.Controls.Add(new Label { Text = "Kelimeler, aradaki mesafeyi kapatır.", AutoSize = true, Location = new Point(0, 2), ForeColor = Color.FromArgb(27, 46, 65), Font = new Font("Segoe UI", 20, FontStyle.Bold) });
        heading.Controls.Add(new Label { Text = "Metnini yaz, dilleri seç ve çevirini hemen gör.", AutoSize = true, Location = new Point(2, 43), ForeColor = Color.FromArgb(104, 121, 136), Font = new Font("Segoe UI", 9.5f) });
        var badge = new Label { Text = "  MYMEMORY API  ", AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(780, 16), Padding = new Padding(10, 7, 10, 7), BackColor = Color.FromArgb(225, 240, 249), ForeColor = Color.FromArgb(40, 111, 151), Font = new Font("Segoe UI", 8, FontStyle.Bold) };
        heading.Controls.Add(badge);
        heading.Resize += (_, _) => badge.Left = heading.ClientSize.Width - badge.Width - 2;
        layout.Controls.Add(heading, 0, 0);

        var languageRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(0, 6, 0, 8) };
        languageRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        languageRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
        languageRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _sourceLanguage = CreateLanguagePicker("Kaynak dil", "en");
        _targetLanguage = CreateLanguagePicker("Hedef dil", "tr");
        var swap = CreateButton("⇄", Color.White, Color.FromArgb(69, 106, 137));
        swap.Dock = DockStyle.Fill;
        swap.Margin = new Padding(7, 4, 7, 3);
        swap.Font = new Font("Segoe UI Symbol", 17, FontStyle.Bold);
        swap.AccessibleName = "Dilleri değiştir";
        swap.Click += (_, _) => SwapLanguages();
        languageRow.Controls.Add(_sourceLanguage, 0, 0);
        languageRow.Controls.Add(swap, 1, 0);
        languageRow.Controls.Add(_targetLanguage, 2, 0);
        layout.Controls.Add(languageRow, 0, 1);

        var cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 4, 0, 6) };
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _sourceText = new TextBox { Multiline = true, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, WordWrap = true, AcceptsReturn = true, AcceptsTab = true, Font = new Font("Segoe UI", 12), ForeColor = Color.FromArgb(35, 51, 66), BackColor = Color.White, PlaceholderText = "Çevirmek istediğin metni buraya yaz…", AccessibleName = "Çevrilecek metin", MaxLength = 500 };
        _resultText = new TextBox { Multiline = true, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, WordWrap = true, ReadOnly = true, Font = new Font("Segoe UI", 12), ForeColor = Color.FromArgb(35, 51, 66), BackColor = Color.FromArgb(250, 252, 254), PlaceholderText = "Çeviri burada görünecek.", AccessibleName = "Çeviri sonucu" };
        _sourceText.TextChanged += (_, _) => UpdateByteCount();
        cards.Controls.Add(CreateTextCard("METİN", "Kaynak metnini yaz veya yapıştır.", _sourceText, true), 0, 0);
        _sourceCount = (Label)_sourceText.Tag!;
        cards.Controls.Add(CreateTextCard("ÇEVİRİ", "Sonuç burada görüntülenir.", _resultText, false), 1, 0);
        layout.Controls.Add(cards, 0, 2);

        var actions = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 14, 0, 0) };
        _translate = CreateButton("Çevir  →", Color.FromArgb(39, 130, 186), Color.White);
        _translate.Size = new Size(168, 46);
        _translate.Location = new Point(0, 14);
        _translate.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        _translate.Click += async (_, _) => await TranslateAsync();
        actions.Controls.Add(_translate);
        var clear = CreateButton("Temizle", Color.FromArgb(226, 233, 239), Color.FromArgb(61, 80, 96));
        clear.Size = new Size(102, 46);
        clear.Location = new Point(180, 14);
        clear.Click += (_, _) => ClearTranslation();
        actions.Controls.Add(clear);
        _copy = CreateButton("Sonucu kopyala", Color.White, Color.FromArgb(55, 91, 119));
        _copy.Size = new Size(146, 46);
        _copy.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _copy.Location = new Point(690, 14);
        _copy.Enabled = false;
        _copy.Click += (_, _) => CopyResult();
        actions.Controls.Add(_copy);
        actions.Resize += (_, _) => _copy.Left = actions.ClientSize.Width - _copy.Width;

        var status = new Panel { Location = new Point(300, 14), Size = new Size(330, 46), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BackColor = Color.Transparent };
        _statusDot = new Label { Text = "●", AutoSize = true, Location = new Point(0, 13), ForeColor = Color.FromArgb(85, 151, 127), Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        _statusText = new Label { Text = "Hazır · Ctrl + Enter ile çevir", AutoSize = false, Location = new Point(19, 5), Size = new Size(300, 34), ForeColor = Color.FromArgb(99, 117, 133), Font = new Font("Segoe UI", 8.5f), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        status.Controls.Add(_statusDot); status.Controls.Add(_statusText);
        actions.Controls.Add(status);
        actions.Resize += (_, _) => status.Width = Math.Max(100, _copy.Left - status.Left - 14);
        layout.Controls.Add(actions, 0, 3);
    }

    private ComboBox CreateLanguagePicker(string accessibleName, string defaultCode)
    {
        var picker = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10), BackColor = Color.White, ForeColor = Color.FromArgb(44, 64, 82), IntegralHeight = false, AccessibleName = accessibleName, Margin = new Padding(0, 5, 0, 5) };
        picker.Items.AddRange(Languages);
        picker.SelectedItem = Languages.First(language => language.Code == defaultCode);
        return picker;
    }

    private static Panel CreateTextCard(string heading, string subheading, TextBox editor, bool source)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = source ? Color.White : Color.FromArgb(250, 252, 254), Padding = new Padding(18), Margin = new Padding(0, 0, 9, 0) };
        if (!source) card.Margin = new Padding(9, 0, 0, 0);
        card.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(222, 229, 235));
            e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, card.Width - 1), Math.Max(0, card.Height - 1));
            if (source)
            {
                using var accent = new SolidBrush(Color.FromArgb(71, 153, 202));
                e.Graphics.FillRectangle(accent, 0, 0, 3, card.Height);
            }
        };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        card.Controls.Add(layout);
        var labels = new Panel { Dock = DockStyle.Fill };
        labels.Controls.Add(new Label { Text = heading, AutoSize = true, Location = new Point(0, 1), ForeColor = Color.FromArgb(51, 74, 94), Font = new Font("Segoe UI", 8, FontStyle.Bold) });
        labels.Controls.Add(new Label { Text = subheading, AutoSize = true, Location = new Point(0, 22), ForeColor = Color.FromArgb(133, 148, 160), Font = new Font("Segoe UI", 8) });
        layout.Controls.Add(labels, 0, 0);
        layout.Controls.Add(editor, 0, 1);
        var footer = new Panel { Dock = DockStyle.Fill };
        if (source)
        {
            var count = new Label { Name = "sourceByteCount", Text = "0 / 500 bayt", Dock = DockStyle.Right, Width = 104, ForeColor = Color.FromArgb(128, 143, 154), Font = new Font("Segoe UI", 8), TextAlign = ContentAlignment.MiddleRight };
            editor.Tag = count;
            footer.Controls.Add(count);
            footer.Controls.Add(new Label { Text = "Metin servise gönderilir", Dock = DockStyle.Left, Width = 170, ForeColor = Color.FromArgb(151, 163, 171), Font = new Font("Segoe UI", 7.5f), TextAlign = ContentAlignment.MiddleLeft });
        }
        layout.Controls.Add(footer, 0, 2);
        return card;
    }

    private static Button CreateButton(string text, Color back, Color fore) => new()
    {
        Text = text, BackColor = back, ForeColor = fore, FlatStyle = FlatStyle.Flat,
        FlatAppearance = { BorderSize = 0 }, Cursor = Cursors.Hand,
        Font = new Font("Segoe UI", 9, FontStyle.Bold), UseVisualStyleBackColor = false,
        AccessibleRole = AccessibleRole.PushButton
    };

    private void UpdateByteCount()
    {
        var bytes = Encoding.UTF8.GetByteCount(_sourceText.Text);
        if (_sourceCount is not null)
        {
            _sourceCount.Text = $"{bytes} / 500 bayt";
            _sourceCount.ForeColor = bytes > 470 ? Color.FromArgb(178, 105, 47) : Color.FromArgb(128, 143, 154);
        }
    }

    private async Task TranslateAsync()
    {
        if (_isTranslating) return;
        var text = _sourceText.Text.Trim();
        if (text.Length == 0) { SetStatus("Önce çevrilecek metni yaz.", true); _sourceText.Focus(); return; }
        var byteCount = Encoding.UTF8.GetByteCount(text);
        if (byteCount > 500) { SetStatus("Metin 500 bayt sınırını aşıyor. Kısaltıp tekrar dene.", true); return; }
        if (_sourceLanguage.SelectedItem is not LanguageOption source || _targetLanguage.SelectedItem is not LanguageOption target) return;
        if (source.Code == target.Code) { SetStatus("Kaynak ve hedef dil farklı olmalı.", true); return; }

        _requestCancellation?.Dispose();
        _requestCancellation = new CancellationTokenSource();
        _isTranslating = true;
        _translate.Enabled = false;
        _translate.Text = "Çevriliyor…";
        SetStatus("Çeviri servisine bağlanılıyor…");
        try
        {
            var result = await _service.TranslateAsync(text, source, target, _requestCancellation.Token);
            _resultText.Text = result.Text;
            _copy.Enabled = true;
            var entry = new HistoryEntry(text, result.Text, source, target, DateTime.Now);
            _recent.Insert(0, entry);
            if (_recent.Count > 10) _recent.RemoveAt(_recent.Count - 1);
            _historyList.Items.Clear();
            foreach (var item in _recent) _historyList.Items.Add(item);
            _historyList.SelectedIndex = -1;
            SetStatus($"Çeviri tamamlandı · {DateTime.Now:HH:mm}");
        }
        catch (OperationCanceledException) when (_requestCancellation?.IsCancellationRequested == true)
        {
            SetStatus("İstek iptal edildi.", true);
        }
        catch (HttpRequestException)
        {
            SetStatus("İnternet bağlantısı kurulamadı. Bağlantını kontrol edip tekrar dene.", true);
        }
        catch (TaskCanceledException)
        {
            SetStatus("Çeviri servisi zamanında yanıt vermedi. Biraz sonra tekrar dene.", true);
        }
        catch (TranslationServiceException ex)
        {
            SetStatus($"Çeviri alınamadı: {ex.Message}", true);
        }
        catch (JsonException)
        {
            SetStatus("Servisten okunamayan bir yanıt geldi. Biraz sonra tekrar dene.", true);
        }
        finally
        {
            _isTranslating = false;
            _translate.Enabled = true;
            _translate.Text = "Çevir  →";
        }
    }

    private void SwapLanguages()
    {
        var selectedSource = _sourceLanguage.SelectedItem;
        _sourceLanguage.SelectedItem = _targetLanguage.SelectedItem;
        _targetLanguage.SelectedItem = selectedSource;
        if (!string.IsNullOrWhiteSpace(_resultText.Text))
        {
            _sourceText.Text = _resultText.Text;
            _resultText.Clear();
            _copy.Enabled = false;
            SetStatus("Diller değiştirildi. Yeni metni çevirebilirsin.");
        }
    }

    private void ClearTranslation()
    {
        if (_isTranslating) _requestCancellation?.Cancel();
        _sourceText.Clear();
        _resultText.Clear();
        _copy.Enabled = false;
        SetStatus("Hazır · Ctrl + Enter ile çevir");
        _sourceText.Focus();
    }

    private void CopyResult()
    {
        if (string.IsNullOrWhiteSpace(_resultText.Text)) return;
        try { Clipboard.SetText(_resultText.Text); SetStatus("Çeviri panoya kopyalandı."); }
        catch (ExternalException) { SetStatus("Panoya erişilemedi. Tekrar deneyebilirsin.", true); }
    }

    private void LoadHistorySelection()
    {
        if (_historyList.SelectedItem is not HistoryEntry entry) return;
        _sourceText.Text = entry.SourceText;
        _resultText.Text = entry.ResultText;
        _sourceLanguage.SelectedItem = Languages.First(language => language.Code == entry.Source.Code);
        _targetLanguage.SelectedItem = Languages.First(language => language.Code == entry.Target.Code);
        _copy.Enabled = true;
        SetStatus($"Geçmişten yüklendi · {entry.CreatedAt:HH:mm}");
    }

    private void DrawHistoryItem(object? sender, DrawItemEventArgs e)
    {
        e.Graphics.Clear(Color.FromArgb(22, 37, 56));
        if (e.Index < 0 || e.Index >= _historyList.Items.Count || _historyList.Items[e.Index] is not HistoryEntry entry) return;
        if ((e.State & DrawItemState.Selected) != 0)
        {
            using var selected = new SolidBrush(Color.FromArgb(41, 61, 81));
            e.Graphics.FillRectangle(selected, e.Bounds);
        }
        var route = $"{entry.Source.Code.ToUpperInvariant()}  →  {entry.Target.Code.ToUpperInvariant()}";
        TextRenderer.DrawText(e.Graphics, route, new Font("Segoe UI", 8, FontStyle.Bold), new Point(e.Bounds.X + 7, e.Bounds.Y + 7), Color.FromArgb(115, 192, 224));
        TextRenderer.DrawText(e.Graphics, entry.SourceText.Replace("\r", " ").Replace("\n", " "), new Font("Segoe UI", 8.5f), new Rectangle(e.Bounds.X + 7, e.Bounds.Y + 27, e.Bounds.Width - 14, 18), Color.FromArgb(233, 240, 245), TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        TextRenderer.DrawText(e.Graphics, entry.ResultText.Replace("\r", " ").Replace("\n", " "), new Font("Segoe UI", 8), new Rectangle(e.Bounds.X + 7, e.Bounds.Y + 48, e.Bounds.Width - 14, 17), Color.FromArgb(160, 179, 194), TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
    }

    private void SetStatus(string text, bool isError = false)
    {
        _statusText.Text = text;
        _statusText.ForeColor = isError ? Color.FromArgb(177, 77, 67) : Color.FromArgb(99, 117, 133);
        _statusDot.ForeColor = isError ? Color.FromArgb(193, 89, 72) : Color.FromArgb(85, 151, 127);
    }

    private sealed record HistoryEntry(string SourceText, string ResultText, LanguageOption Source, LanguageOption Target, DateTime CreatedAt);
}
