using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

[assembly: System.Reflection.AssemblyVersion("0.7.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.7.0.0")]

[Serializable] public class Receipt {
    public string Code, Client, Phone, Receiver, ReceiverPhone, Notes, Business;
    public DateTime Created;
}
[Serializable] public class Records {
    public string Business = "";
    public List<Receipt> Items = new List<Receipt>();
}
public static class IdentificationCode {
    // 32 characters, without 0, 1, I or O, to make codes easier to read aloud.
    const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
    public static string Create(HashSet<string> existing) {
        var bytes = new byte[5];
        using (var random = new System.Security.Cryptography.RNGCryptoServiceProvider()) {
            for (int attempt = 0; attempt < 1024; attempt++) {
                random.GetBytes(bytes);
                string candidate = new string(bytes.Select(b => Alphabet[b & 31]).ToArray());
                if (candidate.Any(Char.IsDigit) && candidate.Any(Char.IsLetter) && !existing.Contains(candidate)) return candidate;
            }
        }
        throw new IOException("Não foi possível gerar um código disponível. Tente novamente.");
    }
}
public static class Storage {
    public static Records Read(string path) {
        if (!File.Exists(path)) return new Records();
        using (var stream = File.OpenRead(path)) return (Records)new XmlSerializer(typeof(Records)).Deserialize(stream);
    }
    public static void Write(string path, Records data) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None)) {
            new XmlSerializer(typeof(Records)).Serialize(stream, data);
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else File.Move(temp, path);
    }
}
public static class Paper {
    public static void Draw(Graphics g, RectangleF bounds, Receipt record) {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float half = bounds.Height / 2;
        using (var pen = new Pen(Color.Gray, 0.7f)) {
            pen.DashStyle = DashStyle.Dash;
            g.DrawLine(pen, bounds.Left, bounds.Top + half, bounds.Right, bounds.Top + half);
        }
        Copy(g, new RectangleF(bounds.Left, bounds.Top, bounds.Width, half), record);
        Copy(g, new RectangleF(bounds.Left, bounds.Top + half, bounds.Width, half), record);
    }
    static void Text(Graphics g, string text, float size, FontStyle style, RectangleF rect, StringAlignment alignment) {
        using (var format = new StringFormat { Alignment = alignment, Trimming = StringTrimming.EllipsisCharacter }) {
            float fitted = size;
            while (fitted > 8) {
                using (var candidate = new Font("Arial", fitted, style))
                    if (g.MeasureString(text ?? "", candidate, (int)rect.Width, format).Height <= rect.Height) break;
                fitted -= 0.5f;
            }
            using (var font = new Font("Arial", fitted, style)) g.DrawString(text ?? "", font, Brushes.Black, rect, format);
        }
    }
    static void Copy(Graphics g, RectangleF box, Receipt r) {
        float x = box.Left + 18, y = box.Top + 22, w = box.Width - 36;
        Text(g, String.IsNullOrWhiteSpace(r.Business) ? "COMPROVANTE DE IDENTIFICAÇÃO" : r.Business, 15, FontStyle.Bold, new RectangleF(x, y, w, 46), StringAlignment.Near);
        y += 50;
        using (var border = new Pen(Color.Black, 1.8f)) g.DrawRectangle(border, x, y, w, 116);
        Text(g, "CÓDIGO DE IDENTIFICAÇÃO", 10, FontStyle.Bold, new RectangleF(x + 10, y + 10, w - 20, 20), StringAlignment.Center);
        Code(g, r.Code, new RectangleF(x + 14, y + 31, w - 28, 78));
        y += 128;
        Text(g, "CLIENTE / EMPRESA", 9, FontStyle.Bold, new RectangleF(x, y, w, 18), StringAlignment.Near);
        y += 18;
        Text(g, r.Client, 22, FontStyle.Bold, new RectangleF(x, y, w, 52), StringAlignment.Near);
        y += 60;
        Text(g, "Data: " + r.Created.ToString("dd/MM/yyyy HH:mm"), 10, FontStyle.Regular, new RectangleF(x, y, w, 22), StringAlignment.Near);
        y += 30;
        using (var pen = new Pen(Color.LightGray)) g.DrawLine(pen, x, y, x + w, y);
        y += 12;
        Field(g, "Telefone do cliente", r.Phone, x, ref y, w);
        Field(g, "Quem vai receber", r.Receiver, x, ref y, w);
        Field(g, "Telefone de quem recebe", r.ReceiverPhone, x, ref y, w);
        if (!String.IsNullOrWhiteSpace(r.Notes)) {
            Text(g, "Observações", 9, FontStyle.Bold, new RectangleF(x, y, w, 18), StringAlignment.Near);
            y += 19;
            Text(g, r.Notes, 10, FontStyle.Regular, new RectangleF(x, y, w, box.Bottom - 40 - y), StringAlignment.Near);
        }
        Text(g, "Guarde este comprovante e informe o código para identificar seus itens.", 9, FontStyle.Regular,
            new RectangleF(x, box.Bottom - 30, w, 20), StringAlignment.Near);
    }
    static void Code(Graphics g, string value, RectangleF rect) {
        using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) {
            float size = 52;
            while (size > 8) {
                using (var font = new Font("Arial", size, FontStyle.Bold)) {
                    SizeF measured = g.MeasureString(value ?? "", font, new SizeF(10000, 10000), format);
                    if (measured.Width <= rect.Width && measured.Height <= rect.Height) {
                        g.DrawString(value ?? "", font, Brushes.Black, rect, format); return;
                    }
                }
                size -= 0.5f;
            }
            Text(g, value, 8, FontStyle.Bold, rect, StringAlignment.Center);
        }
    }
    static void Field(Graphics g, string label, string value, float x, ref float y, float w) {
        if (String.IsNullOrWhiteSpace(value)) return;
        Text(g, label + ": " + value, 11, FontStyle.Regular, new RectangleF(x, y, w, 34), StringAlignment.Near);
        y += 36;
    }
}
public class MainForm : Form {
    TextBox client, phone, receiver, receiverPhone, notes, search, code;
    Label status;
    ListBox history;
    Records data;
    Receipt current;
    string dataPath;
    public MainForm(string path) {
        dataPath = path;
        try { data = Storage.Read(path); }
        catch (Exception e) { throw new IOException("Não foi possível abrir o histórico. Seus dados não foram substituídos.\nArquivo: " + path + "\n" + e.Message); }
        Text = "Comprovantes de clientes";
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(244, 247, 250);
        Size = new Size(1030, 800);
        MinimumSize = new Size(950, 740);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        Controls.Add(layout);
        var editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 18, Padding = new Padding(0, 0, 24, 0) };
        layout.Controls.Add(editor, 0, 0);
        Add(editor, new Label { Text = "Comprovante do cliente", Font = new Font("Segoe UI", 21, FontStyle.Bold), AutoSize = true }, 50);
        Add(editor, new Label { Text = "Duas vias iguais em uma folha A4. Só o nome é obrigatório.", AutoSize = true }, 28);
        client = Input(editor, "Nome do cliente ou empresa *", 90, true);
        phone = Input(editor, "Telefone do cliente (opcional)", 35);
        receiver = Input(editor, "Nome de quem vai receber (opcional)", 90);
        receiverPhone = Input(editor, "Telefone de quem recebe (opcional)", 35);
        Add(editor, new Label { Text = "Observações (opcional, até 180 caracteres)", AutoSize = true }, 25);
        notes = new TextBox { Multiline = true, MaxLength = 180, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, AcceptsReturn = false };
        Add(editor, notes, 68);
        Add(editor, new Label { Text = "Código de identificação — gerado ao imprimir ou copiar", AutoSize = true }, 25);
        var codeRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        codeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        codeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        var codePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(225, 238, 250), Padding = new Padding(8), BorderStyle = BorderStyle.FixedSingle };
        code = new TextBox { ReadOnly = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 30, FontStyle.Bold), BackColor = codePanel.BackColor, ForeColor = Color.FromArgb(14, 61, 103), BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Center, ShortcutsEnabled = true };
        codePanel.Controls.Add(code);
        codeRow.Controls.Add(codePanel, 0, 0);
        var copyButton = Button("Copiar código", delegate { CopyCode(); }, false);
        copyButton.Anchor = AnchorStyles.Left;
        codeRow.Controls.Add(copyButton, 1, 0);
        Add(editor, codeRow, 74);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        buttons.Controls.Add(Button("Imprimir", delegate { Print(false); }, true));
        buttons.Controls.Add(Button("Visualizar", delegate { Print(true); }, false));
        buttons.Controls.Add(Button("Novo", delegate { NewRecord(); }, false));
        Add(editor, buttons, 51);
        status = new Label { Dock = DockStyle.Fill, Text = "Pronto para um novo atendimento.", ForeColor = Color.FromArgb(45, 77, 103) };
        Add(editor, status, 55);
        var sidebar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, BackColor = Color.White, Padding = new Padding(16) };
        layout.Controls.Add(sidebar, 1, 0);
        Add(sidebar, new Label { Text = "Histórico", Font = new Font("Segoe UI", 16, FontStyle.Bold), AutoSize = true }, 40);
        Add(sidebar, new Label { Text = "Buscar por nome, código ou telefone", AutoSize = true }, 30);
        search = new TextBox { Dock = DockStyle.Fill }; Add(sidebar, search, 38);
        history = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, DisplayMember = "Title" };
        int index = sidebar.Controls.Count;
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); sidebar.Controls.Add(history, 0, index);
        Add(sidebar, Button("Abrir selecionado", delegate { OpenRecord(); }, false), 49);
        Add(sidebar, Button("Salvar cópia do histórico", delegate { Backup(); }, false), 49);
        Add(sidebar, new Label { Text = "Os dados ficam neste computador. Faça cópias do histórico regularmente.", Dock = DockStyle.Fill, ForeColor = Color.DimGray }, 60);
        search.TextChanged += delegate { RefreshHistory(); };
        history.DoubleClick += delegate { OpenRecord(); };
        foreach (var input in new[] { client, phone, receiver, receiverPhone, notes }) input.TextChanged += delegate { UpdateCode(); };
        code.SizeChanged += delegate { FitCode(); };
        AcceptButton = null;
        Shown += delegate { client.Focus(); };
        RefreshHistory();
    }
    static void Add(TableLayoutPanel panel, Control control, int height) {
        int row = panel.Controls.Count;
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        panel.Controls.Add(control, 0, row);
    }
    static TextBox Input(TableLayoutPanel panel, string label, int max, bool prominent = false) {
        Add(panel, new Label { Text = label, AutoSize = true }, 25);
        var input = new TextBox { Dock = DockStyle.Top, MaxLength = max };
        if (prominent) input.Font = new Font("Segoe UI", 18, FontStyle.Bold);
        Add(panel, input, prominent ? 52 : 40); return input;
    }
    static Button Button(string text, EventHandler action, bool primary) {
        var button = new Button { Text = text, AutoSize = true, Height = 37, MinimumSize = new Size(100, 37), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, BackColor = primary ? Color.FromArgb(22, 95, 159) : Color.White, ForeColor = primary ? Color.White : Color.FromArgb(25, 45, 65), Padding = new Padding(8, 0, 8, 0) };
        button.Click += action; return button;
    }
    Receipt Snapshot() {
        // Preserve the original heading only when reopening a receipt from version 1.0.
        return new Receipt { Business = current == null ? "" : current.Business, Client = client.Text.Trim(), Phone = phone.Text.Trim(), Receiver = receiver.Text.Trim(), ReceiverPhone = receiverPhone.Text.Trim(), Notes = System.Text.RegularExpressions.Regex.Replace(notes.Text.Trim(), @"\s+", " ") };
    }
    static bool Equal(Receipt a, Receipt b) {
        return a != null && a.Business == b.Business && a.Client == b.Client && a.Phone == b.Phone && a.Receiver == b.Receiver && a.ReceiverPhone == b.ReceiverPhone && a.Notes == b.Notes;
    }
    Receipt SaveRecord() {
        Receipt record = Snapshot();
        if (String.IsNullOrWhiteSpace(record.Client)) { MessageBox.Show(this, "Preencha o nome do cliente ou da empresa para continuar.", "Nome do cliente ou empresa", MessageBoxButtons.OK, MessageBoxIcon.Information); client.Focus(); return null; }
        if (Equal(current, record)) return current;
        record.Created = DateTime.Now;
        record.Code = IdentificationCode.Create(new HashSet<string>(data.Items.Select(r => r.Code), StringComparer.OrdinalIgnoreCase));
        data.Items.Insert(0, record);
        try { Storage.Write(dataPath, data); }
        catch { data.Items.Remove(record); throw; }
        current = record; UpdateCode(); RefreshHistory();
        status.Text = "Salvo: " + record.Code + "\nReimpressões mantêm o mesmo código.";
        return record;
    }
    void UpdateCode() {
        bool unchanged = Equal(current, Snapshot());
        code.Text = unchanged ? current.Code : "";
        FitCode();
        if (current != null) status.Text = unchanged
            ? "Código: " + current.Code + "\nReimpressões mantêm o mesmo código."
            : "Dados alterados. Imprimir ou copiar gera um novo código.";
    }
    void FitCode() {
        // Keep legacy longer codes fully visible as well as the new five-character codes.
        float size = 30;
        while (size > 10) {
            using (var candidate = new Font("Segoe UI", size, FontStyle.Bold)) {
                if (TextRenderer.MeasureText(code.Text, candidate, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width <= Math.Max(1, code.ClientSize.Width - 12)) break;
            }
            size -= 1;
        }
        if (code.Font.Size != size) { Font old = code.Font; code.Font = new Font("Segoe UI", size, FontStyle.Bold); old.Dispose(); }
    }
    string SaveAndCopyCode(Action<string> writeClipboard) {
        Receipt record = SaveRecord(); if (record == null) return null;
        writeClipboard(record.Code);
        status.Text = "Código copiado: " + record.Code + "\nUse Ctrl+V para colar onde precisar.";
        return record.Code;
    }
    void CopyCode() {
        try { SaveAndCopyCode(delegate(string value) { Clipboard.SetText(value, TextDataFormat.UnicodeText); }); }
        catch (Exception e) { MessageBox.Show(this, "Não foi possível salvar ou copiar o código.\n" + e.Message + "\nSe o código já aparece na tela, selecione-o e use Ctrl+C.", "Copiar código", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    void Print(bool preview) {
        try {
            Receipt record = SaveRecord(); if (record == null) return;
            using (var document = new PrintDocument()) {
                document.DocumentName = "Comprovante " + record.Code;
                document.DefaultPageSettings.PaperSize = new PaperSize("A4", 827, 1169);
                document.DefaultPageSettings.Landscape = false;
                document.DefaultPageSettings.Margins = new Margins(35, 35, 35, 35);
                document.PrintPage += delegate(object sender, PrintPageEventArgs e) {
                    e.Graphics.TranslateTransform(-e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY);
                    Paper.Draw(e.Graphics, e.MarginBounds, record); e.HasMorePages = false;
                };
                if (preview) {
                    if (!document.PrinterSettings.IsValid) { MessageBox.Show(this, "Instale uma impressora no Windows para visualizar e imprimir. Você também pode usar Microsoft Print to PDF.", "Impressora não encontrada"); return; }
                    using (var dialog = new PrintPreviewDialog { Document = document, Width = 950, Height = 850 }) {
                        // Printing always goes through our printer-selection dialog.
                        foreach (Control c in dialog.Controls) { var bar = c as ToolStrip; if (bar != null && bar.Items.Count > 0) bar.Items[0].Visible = false; }
                        dialog.ShowDialog(this);
                    }
                } else {
                    using (var dialog = new PrintDialog { Document = document, UseEXDialog = true, AllowSomePages = false, AllowSelection = false }) {
                        if (dialog.ShowDialog(this) != DialogResult.OK) return;
                        document.DefaultPageSettings.PaperSize = new PaperSize("A4", 827, 1169);
                        document.DefaultPageSettings.Landscape = false;
                        document.DefaultPageSettings.Margins = new Margins(35, 35, 35, 35);
                        document.Print();
                        status.Text = "Enviado à impressora: " + document.PrinterSettings.PrinterName + "\nCódigo: " + record.Code;
                    }
                }
            }
        } catch (Exception e) { MessageBox.Show(this, "Não foi possível concluir.\n" + e.Message, "Comprovantes", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    void NewRecord() {
        if (!CanLeave()) return;
        current = null; client.Clear(); phone.Clear(); receiver.Clear(); receiverPhone.Clear(); notes.Clear();
        code.Clear();
        status.Text = "Pronto para um novo atendimento."; client.Focus();
    }
    bool CanLeave() {
        var value = Snapshot();
        bool dirty = current != null ? !Equal(current, value) : value.Client.Length + value.Phone.Length + value.Receiver.Length + value.ReceiverPhone.Length + value.Notes.Length > 0;
        return !dirty || MessageBox.Show(this, "Descartar as informações que ainda não foram salvas?", "Dados não salvos", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { if (!CanLeave()) e.Cancel = true; base.OnFormClosing(e); }
    class Entry { public Receipt Value; public string Title { get { return Value.Client + " — " + Value.Code; } } }
    void RefreshHistory() {
        string query = search.Text.Trim(); history.Items.Clear();
        foreach (var r in data.Items.Where(r => (r.Client + " " + r.Code + " " + r.Phone + " " + r.Receiver + " " + r.ReceiverPhone).IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0)) history.Items.Add(new Entry { Value = r });
    }
    void OpenRecord() {
        var entry = history.SelectedItem as Entry; if (entry == null || !CanLeave()) return;
        current = entry.Value; client.Text = current.Client; phone.Text = current.Phone;
        receiver.Text = current.Receiver; receiverPhone.Text = current.ReceiverPhone; notes.Text = current.Notes;
        UpdateCode();
        status.Text = "Código: " + current.Code + "\nAlterar os dados gera um novo comprovante.";
    }
    void Backup() {
        using (var dialog = new SaveFileDialog { Filter = "Histórico XML|*.xml", FileName = "Historico-comprovantes-" + DateTime.Now.ToString("yyyy-MM-dd") + ".xml" }) {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { Storage.Write(dialog.FileName, data); MessageBox.Show(this, "Cópia do histórico salva.", "Cópia de segurança"); }
            catch (Exception e) { MessageBox.Show(this, e.Message, "Erro ao salvar cópia"); }
        }
    }
    public void VerifyWorkflow() {
        // Existing version 1.0 history must keep its original code and heading.
        history.SelectedIndex = 0; OpenRecord();
        string originalCode = current.Code, originalHeading = current.Business;
        int originalCount = data.Items.Count;
        string captured = null;
        SaveAndCopyCode(delegate(string value) { captured = value; });
        if (captured != originalCode || code.Text != originalCode || current.Business != originalHeading || data.Items.Count != originalCount)
            throw new Exception("Compatibilidade do histórico anterior falhou.");
        NewRecord();
        if (code.Text != "") throw new Exception("Novo atendimento manteve o código anterior.");
        client.Text = "Comércio São José Ltda.";
        SaveAndCopyCode(delegate(string value) { captured = value; });
        var first = current;
        if (first == null || first.Phone != "" || first.Receiver != "") throw new Exception("Campos opcionais impediram o cadastro.");
        if (first.Code.Length != 5 || !first.Code.Any(Char.IsDigit) || !first.Code.Any(Char.IsLetter)) throw new Exception("Código curto inválido.");
        if (first.Business != "" || first.Client != client.Text) throw new Exception("Campo único de cliente/empresa falhou.");
        if (captured != first.Code || code.Text != first.Code || Storage.Read(dataPath).Items[0].Code != captured)
            throw new Exception("Código copiado não corresponde ao comprovante salvo.");
        int savedCount = data.Items.Count;
        SaveAndCopyCode(delegate(string value) { captured = value; });
        if (captured != first.Code || data.Items.Count != savedCount) throw new Exception("Copiar duas vezes duplicou o cadastro.");
        var same = SaveRecord();
        if (same.Code != first.Code) throw new Exception("Reimpressão alterou o código.");
        phone.Text = "123456";
        if (code.Text != "") throw new Exception("Código anterior permaneceu após alteração.");
        SaveAndCopyCode(delegate(string value) { captured = value; });
        var changed = current;
        if (changed.Code == first.Code) throw new Exception("Alteração não gerou novo código.");
        if (captured != changed.Code || code.Text != changed.Code) throw new Exception("Cópia após alteração usou código antigo.");
        search.Text = changed.Code;
        if (history.Items.Count != 1) throw new Exception("Busca por código falhou.");
        history.SelectedIndex = 0; OpenRecord();
        if (SaveRecord().Code != changed.Code) throw new Exception("Histórico perdeu o código.");
        search.Text = "";
        SaveAndCopyCode(delegate(string value) { captured = value; });
    }
    public void VerifyCodeAfterReopen() {
        history.SelectedIndex = 0; OpenRecord();
        string oldCode = current.Code;
        if (SaveAndCopyCode(delegate(string value) { }) != oldCode || oldCode.Length != 5)
            throw new Exception("Código curto mudou após reabrir o programa.");
        var previousCodes = new HashSet<string>(data.Items.Select(r => r.Code), StringComparer.OrdinalIgnoreCase);
        NewRecord(); client.Text = "Novo atendimento após reabrir";
        string fresh = SaveAndCopyCode(delegate(string value) { });
        if (previousCodes.Contains(fresh) || fresh.Length != 5) throw new Exception("Código repetido após reabrir.");
    }
}
public static class Program {
    [STAThread] public static int Main(string[] args) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 2 && args[0] == "--self-test") return SelfTest(args[1]);
        bool first;
        using (var mutex = new Mutex(true, "Local\\ComprovantesCliente.App", out first)) {
            if (!first) { MessageBox.Show("O programa já está aberto.", "Comprovantes"); return 0; }
            try { Application.Run(new MainForm(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ComprovantesCliente", "historico.xml"))); return 0; }
            catch (Exception e) { MessageBox.Show(e.Message, "Erro ao abrir", MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }
        }
    }
    static int SelfTest(string folder) {
        try {
            Directory.CreateDirectory(folder);
            var generated = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < 2000; i++) {
                string value = IdentificationCode.Create(generated);
                if (!System.Text.RegularExpressions.Regex.IsMatch(value, @"^[2-9A-HJ-NP-Z]{5}$") || !value.Any(Char.IsDigit) || !value.Any(Char.IsLetter) || !generated.Add(value))
                    throw new Exception("Formato ou unicidade dos códigos falhou.");
            }
            string path = Path.Combine(folder, "test-data.xml");
            var record = new Receipt { Code = "261204-A1B2C3D4E5", Client = "João da Silva", Created = new DateTime(2026, 12, 4, 14, 30, 0), Business = "Minha empresa", Phone = "", Receiver = "", ReceiverPhone = "", Notes = "" };
            var data = new Records(); data.Items.Add(record); Storage.Write(path, data);
            if (Storage.Read(path).Items[0].Client != record.Client) throw new Exception("Falha no armazenamento Unicode.");
            Storage.Write(path, data); if (!File.Exists(path + ".bak")) throw new Exception("Falha no backup automático.");
            Render(folder, "comprovante-minimo.png", record);
            record.Code = "K7M4P";
            record.Client = "Comércio São José Ltda.";
            record.Business = "";
            record.Phone = "(11) 99999-9999"; record.Receiver = "José Antônio de Souza Santos Oliveira da Costa";
            record.ReceiverPhone = "(11) 98888-8888";
            record.Notes = "Retirada autorizada para a pessoa indicada neste comprovante. Favor entrar em contato antes de comparecer. Atendimento de segunda a sexta-feira, no horário comercial. Obrigado!";
            Render(folder, "comprovante-completo.png", record);
            using (var form = new MainForm(path)) { form.Show(); Application.DoEvents(); form.VerifyWorkflow(); using (var bmp = new Bitmap(form.Width, form.Height)) { form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height)); bmp.Save(Path.Combine(folder, "tela.png")); } form.Hide(); }
            using (var reopened = new MainForm(path)) reopened.VerifyCodeAfterReopen();
            File.WriteAllText(Path.Combine(folder, "test-result.txt"), "PASS: 2000 unique five-character mixed alphanumeric codes without ambiguous characters; short code preserved across restart; new code checked against reopened history; XML Unicode roundtrip; atomic replacement; backup; legacy long codes preserved; unified client/company field; optional fields; copied code equals saved/displayed code; repeated copy without duplicates; stable reprint code; new code after edits; search by code; full and minimal A4 render. Clipboard writer was simulated without changing the user's clipboard.");
            return 0;
        } catch (Exception e) { File.WriteAllText(Path.Combine(folder, "test-error.txt"), e.ToString()); return 1; }
    }
    static void Render(string folder, string name, Receipt record) {
        using (var bitmap = new Bitmap(827, 1169)) { bitmap.SetResolution(100, 100); using (var g = Graphics.FromImage(bitmap)) { g.Clear(Color.White); g.PageUnit = GraphicsUnit.Pixel; Paper.Draw(g, new RectangleF(35, 35, 757, 1099), record); } bitmap.Save(Path.Combine(folder, name)); }
    }
}

