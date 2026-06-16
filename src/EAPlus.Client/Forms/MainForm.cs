using System.Text;
using EAPlus.Client.Network;
using EAPlus.Shared;
using EAPlus.Shared.Dtos;
using EAPlus.Shared.Protocol;
using EAPlus.Shared.Protocol.Payloads;

namespace EAPlus.Client.Forms;

public class MainForm : Form
{
    private readonly bool _admin;
    private readonly string _email;
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };

    private readonly DataGridView _gEventos = NovaGrid();
    private readonly DataGridView _gMinhas = NovaGrid();
    private readonly DataGridView _gMinhaFila = NovaGrid();
    private readonly DataGridView _gInscricoes = NovaGrid();
    private readonly DataGridView _gFila = NovaGrid();
    private readonly DataGridView _gHistorico = NovaGrid();
    private readonly DataGridView _gRelatorio = NovaGrid();

    private RelatorioDto? _ultimoRelatorio;

    public MainForm(bool admin, string email)
    {
        _admin = admin;
        _email = email;
        Text = $"EAPlus — {(admin ? "Administrador" : email)}";
        Width = 840; Height = 580;
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(_tabs);

        TabEventos();
        if (!_admin) TabMinhasInscricoes();
        if (!_admin) TabMinhaFila();
        if (_admin)
        {
            TabCadastrarEvento();
            TabTodasInscricoes();
            TabFila();
            TabHistorico();
            TabRelatorio();
        }
    }

    private static DataGridView NovaGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false
    };

    private static Panel BarraTopo() => new() { Dock = DockStyle.Top, Height = 42 };

    // ---------------- aba do Eventos ----------------
    private void TabEventos()
    {
        var aba = new TabPage("Eventos");
        var barra = BarraTopo();

        var btnRefresh = new Button { Text = "Atualizar", Left = 6, Top = 8, Width = 90 };
        btnRefresh.Click += (s, e) => CarregarEventos();
        barra.Controls.Add(btnRefresh);

        if (!_admin)
        {
            var btnInscrever = new Button { Text = "Inscrever-se", Left = 102, Top = 8, Width = 110 };
            btnInscrever.Click += (s, e) => Inscrever();
            barra.Controls.Add(btnInscrever);
        }

        if (_admin)
        {
            var btnRemover = new Button { Text = "Remover evento", Left = 102, Top = 8, Width = 130 };
            btnRemover.Click += (s, e) =>
            {
                if (_gEventos.CurrentRow?.DataBoundItem is not Evento ev) { MessageBox.Show("Selecione um evento."); return; }
                var confirm = MessageBox.Show($"Remover '{ev.Nome}' e todas as suas inscrições?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (confirm != DialogResult.Yes) return;
                var resp = ClienteTcp.Enviar(Command.RemoverEvento, new BuscarEventoPayload { Nome = ev.Nome });
                MessageBox.Show(resp.Message, "Remoção");
                if (resp.Status == ResponseStatus.Ok) CarregarEventos();
            };
            barra.Controls.Add(btnRemover);
        }

        aba.Controls.Add(_gEventos);
        aba.Controls.Add(barra);
        _tabs.TabPages.Add(aba);
        CarregarEventos();
    }

    private void CarregarEventos()
    {
        var resp = ClienteTcp.Enviar(Command.ListarEventos);
        if (resp.Status != ResponseStatus.Ok) { MessageBox.Show(resp.Message); return; }
        _gEventos.DataSource = ClienteTcp.LerDados<List<Evento>>(resp) ?? new();
    }

    private void Inscrever()
    {
        if (_gEventos.CurrentRow?.DataBoundItem is not Evento ev) { MessageBox.Show("Selecione um evento."); return; }
        var resp = ClienteTcp.Enviar(Command.Inscrever, new InscreverPayload { Email = _email, NomeEvento = ev.Nome });
        MessageBox.Show(resp.Message, "Inscrição");
        CarregarEventos();
        CarregarMinhas();
    }

    private void Cancelar()
    {
        if (_gMinhas.CurrentRow?.DataBoundItem is not InscricaoView iv) { MessageBox.Show("Selecione uma inscrição."); return; }
        var resp = ClienteTcp.Enviar(Command.RemoverInscricao, new InscreverPayload { Email = _email, NomeEvento = iv.EventoNome });
        MessageBox.Show(resp.Message, "Cancelamento");
        CarregarEventos();
        CarregarMinhas();
    }

    // ---------------- aba da Minhas Inscrições ----------------
    private void TabMinhasInscricoes()
    {
        var aba = new TabPage("Minhas Inscrições");
        var barra = BarraTopo();
        var btn = new Button { Text = "Atualizar", Left = 6, Top = 8, Width = 90 };
        btn.Click += (s, e) => CarregarMinhas();
        var btnCancelar = new Button { Text = "Cancelar inscrição", Left = 102, Top = 8, Width = 140 };
        btnCancelar.Click += (s, e) => Cancelar();
        barra.Controls.AddRange(new Control[] { btn, btnCancelar });
        aba.Controls.Add(_gMinhas);
        aba.Controls.Add(barra);
        _tabs.TabPages.Add(aba);
        CarregarMinhas();
    }

    private void CarregarMinhas()
    {
        if (_admin) return;
        var resp = ClienteTcp.Enviar(Command.MinhasInscricoes, new EmailPayload { Email = _email });
        if (resp.Status != ResponseStatus.Ok) return;
        _gMinhas.DataSource = ClienteTcp.LerDados<List<InscricaoView>>(resp) ?? new();
    }

    // ---------------- aba da Minha Fila de Espera ----------------
    private void TabMinhaFila()
    {
        var aba = new TabPage("Fila de Espera");
        var barra = BarraTopo();
        var btn = new Button { Text = "Atualizar", Left = 6, Top = 8, Width = 90 };
        btn.Click += (s, e) => CarregarMinhaFila();
        barra.Controls.Add(btn);
        aba.Controls.Add(_gMinhaFila);
        aba.Controls.Add(barra);
        _tabs.TabPages.Add(aba);
        CarregarMinhaFila();
    }

    private void CarregarMinhaFila()
    {
        if (_admin) return;
        var resp = ClienteTcp.Enviar(Command.MinhaFila, new EmailPayload { Email = _email });
        if (resp.Status != ResponseStatus.Ok) return;
        _gMinhaFila.DataSource = ClienteTcp.LerDados<List<FilaView>>(resp) ?? new();
    }

    // ---------------- aba do Cadastrar Evento ----------------
    private void TabCadastrarEvento()
    {
        var aba = new TabPage("Cadastrar Evento");

        var lblN = new Label { Text = "Nome:", Left = 20, Top = 27, Width = 80 };
        var txtN = new TextBox { Left = 110, Top = 24, Width = 260 };
        var lblC = new Label { Text = "Categoria:", Left = 20, Top = 62, Width = 80 };
        var txtC = new TextBox { Left = 110, Top = 59, Width = 260 };
        var lblV = new Label { Text = "Máx. vagas:", Left = 20, Top = 97, Width = 85 };
        var numV = new NumericUpDown { Left = 110, Top = 94, Width = 80, Minimum = 1, Maximum = 1000, Value = 3 };
        var lblD = new Label { Text = "Data do evento:", Left = 20, Top = 132, Width = 100 };
        var dtD = new DateTimePicker { Left = 130, Top = 128, Width = 150, Format = DateTimePickerFormat.Short };
        var btn = new Button { Text = "Cadastrar", Left = 110, Top = 168, Width = 120 };

        btn.Click += (s, e) =>
        {
            var resp = ClienteTcp.Enviar(Command.CadastrarEvento, new CadastrarEventoPayload
            {
                Nome = txtN.Text.Trim(),
                Categoria = txtC.Text.Trim(),
                MaxVagas = (int)numV.Value,
                DataRealizacao = dtD.Value.Date
            });
            MessageBox.Show(resp.Message, "Cadastro");
            if (resp.Status == ResponseStatus.Ok)
            {
                txtN.Clear(); txtC.Clear(); numV.Value = 3;
                CarregarEventos();
            }
        };

        aba.Controls.AddRange(new Control[] { lblN, txtN, lblC, txtC, lblV, numV, lblD, dtD, btn });
        _tabs.TabPages.Add(aba);
    }

    // ---------------- aba de Todas Inscrições ----------------
    private void TabTodasInscricoes()
    {
        var aba = new TabPage("Inscrições");
        var barra = BarraTopo();
        var btnR = new Button { Text = "Atualizar", Left = 6, Top = 8, Width = 90 };
        btnR.Click += (s, e) => CarregarInscricoes();
        var btnDel = new Button { Text = "Remover selecionada", Left = 102, Top = 8, Width = 160 };
        btnDel.Click += (s, e) =>
        {
            if (_gInscricoes.CurrentRow?.DataBoundItem is not InscricaoView iv) { MessageBox.Show("Selecione uma inscrição."); return; }
            var resp = ClienteTcp.Enviar(Command.RemoverEspecifica, new InscreverPayload { Email = iv.Email, NomeEvento = iv.EventoNome });
            MessageBox.Show(resp.Message, "Remoção");
            CarregarInscricoes();
            CarregarEventos();
        };
        barra.Controls.AddRange(new Control[] { btnR, btnDel });
        aba.Controls.Add(_gInscricoes);
        aba.Controls.Add(barra);
        _tabs.TabPages.Add(aba);
        CarregarInscricoes();
    }

    private void CarregarInscricoes()
    {
        var resp = ClienteTcp.Enviar(Command.ListarInscricoes);
        if (resp.Status != ResponseStatus.Ok) return;
        _gInscricoes.DataSource = ClienteTcp.LerDados<List<InscricaoView>>(resp) ?? new();
    }

    // ---------------- aba da Fila ----------------
    private void TabFila()
    {
        var aba = new TabPage("Fila de Espera");
        var barra = BarraTopo();
        var btn = new Button { Text = "Atualizar", Left = 6, Top = 8, Width = 90 };
        btn.Click += (s, e) => CarregarFila();
        barra.Controls.Add(btn);
        aba.Controls.Add(_gFila);
        aba.Controls.Add(barra);
        _tabs.TabPages.Add(aba);
        CarregarFila();
    }

    private void CarregarFila()
    {
        var resp = ClienteTcp.Enviar(Command.ListarFila);
        if (resp.Status != ResponseStatus.Ok) return;
        _gFila.DataSource = ClienteTcp.LerDados<List<FilaView>>(resp) ?? new();
    }

    // ---------------- aba do Histórico ----------------
    private void TabHistorico()
    {
        var aba = new TabPage("Histórico");
        var barra = BarraTopo();
        var btn = new Button { Text = "Atualizar", Left = 6, Top = 8, Width = 90 };
        btn.Click += (s, e) => CarregarHistorico();
        barra.Controls.Add(btn);
        aba.Controls.Add(_gHistorico);
        aba.Controls.Add(barra);
        _tabs.TabPages.Add(aba);
        CarregarHistorico();
    }

    private void CarregarHistorico()
    {
        var resp = ClienteTcp.Enviar(Command.Historico);
        if (resp.Status != ResponseStatus.Ok) return;
        _gHistorico.DataSource = ClienteTcp.LerDados<List<HistoricoView>>(resp) ?? new();
    }

    // ---------------- aba do Relatório ----------------
    private void TabRelatorio()
    {
        var aba = new TabPage("Relatório");
        var barra = new Panel { Dock = DockStyle.Top, Height = 80 };

        var cmbTipo = new ComboBox
        {
            Left = 6, Top = 9, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbTipo.Items.AddRange(new object[]
        {
            "Data de criação do evento",
            "Data do evento",
            "Quantidade por evento"
        });
        cmbTipo.SelectedIndex = 1; // padrão: Data do evento

        var lblDe = new Label { Text = "De:", Left = 214, Top = 13, Width = 28 };
        var dtDe = new DateTimePicker { Left = 242, Top = 9, Width = 115, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
        var lblAte = new Label { Text = "Até:", Left = 366, Top = 13, Width = 30 };
        var dtAte = new DateTimePicker { Left = 396, Top = 9, Width = 115, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
        var btnGerar = new Button { Text = "Gerar", Left = 520, Top = 8, Width = 80 };
        var btnCsv = new Button { Text = "Exportar .csv", Left = 606, Top = 8, Width = 105 };
        var btnTxt = new Button { Text = "Exportar .txt", Left = 717, Top = 8, Width = 105 };
        var lblTotais = new Label { Left = 6, Top = 48, Width = 820, Height = 22, Font = new Font("Segoe UI", 9, FontStyle.Bold) };

        // Habilita/desabilita datas conforme o tipo selecionado
        cmbTipo.SelectedIndexChanged += (s, e) =>
        {
            bool comData = cmbTipo.SelectedIndex != 2; // índice 2 = Quantidade por evento
            lblDe.Enabled = dtDe.Enabled = lblAte.Enabled = dtAte.Enabled = comData;
        };

        btnGerar.Click += (s, e) =>
        {
            var tipo = cmbTipo.SelectedIndex switch
            {
                0 => TipoRelatorio.DataCriacaoEvento,
                2 => TipoRelatorio.QuantidadePorEvento,
                _ => TipoRelatorio.DataRealizacaoEvento
            };
            bool comData = tipo != TipoRelatorio.QuantidadePorEvento;
            var pl = new RelatorioPayload
            {
                Tipo       = tipo,
                DataInicio = comData && dtDe.Checked  ? (DateTime?)dtDe.Value.Date : null,
                DataFim    = comData && dtAte.Checked ? (DateTime?)dtAte.Value.Date.AddDays(1).AddSeconds(-1) : null
            };
            var resp = ClienteTcp.Enviar(Command.Relatorio, pl);
            if (resp.Status != ResponseStatus.Ok) { MessageBox.Show(resp.Message); return; }
            _ultimoRelatorio = ClienteTcp.LerDados<RelatorioDto>(resp);
            if (_ultimoRelatorio is null) return;
            lblTotais.Text = $"Eventos: {_ultimoRelatorio.TotalEventos}   |   Inscrições: {_ultimoRelatorio.TotalInscricoes}   |   Na fila: {_ultimoRelatorio.TotalNaFila}   |   No período: {_ultimoRelatorio.InscricoesNoPeriodo}";
            _gRelatorio.DataSource = _ultimoRelatorio.Eventos;
        };

        btnCsv.Click += (s, e) =>
        {
            if (_ultimoRelatorio is null) { MessageBox.Show("Gere o relatório primeiro."); return; }
            ExportarCsv(_ultimoRelatorio);
        };

        btnTxt.Click += (s, e) =>
        {
            if (_ultimoRelatorio is null) { MessageBox.Show("Gere o relatório primeiro."); return; }
            ExportarTxt(_ultimoRelatorio);
        };

        barra.Controls.AddRange(new Control[] { cmbTipo, lblDe, dtDe, lblAte, dtAte, btnGerar, btnCsv, btnTxt, lblTotais });
        aba.Controls.Add(_gRelatorio);
        aba.Controls.Add(barra);
        _tabs.TabPages.Add(aba);
    }

    private void ExportarCsv(RelatorioDto r)
    {
        static string Csv(string s) =>
            s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;

        var sb = new StringBuilder();
        sb.AppendLine("Resumo,Valor");
        sb.AppendLine($"Gerado em,{DateTime.Now:g}");
        sb.AppendLine($"Período de,{r.DataInicio?.ToShortDateString() ?? "Todos"}");
        sb.AppendLine($"Período até,{r.DataFim?.ToShortDateString() ?? "Todos"}");
        sb.AppendLine($"Total de eventos,{r.TotalEventos}");
        sb.AppendLine($"Total de inscrições,{r.TotalInscricoes}");
        sb.AppendLine($"Total na fila,{r.TotalNaFila}");
        sb.AppendLine($"Inscrições no período,{r.InscricoesNoPeriodo}");
        sb.AppendLine();
        sb.AppendLine("Evento,Categoria,Inscritos,Máximo,Disponíveis");
        foreach (var ev in r.Eventos)
            sb.AppendLine($"{Csv(ev.Nome)},{Csv(ev.Categoria)},{ev.Ocupadas},{ev.Max},{ev.Max - ev.Ocupadas}");

        using var dlg = new SaveFileDialog { Filter = "Arquivo CSV|*.csv", FileName = "relatorio.csv" };
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("Relatório exportado para:\n" + dlg.FileName, "Exportação");
        }
    }

    private void ExportarTxt(RelatorioDto r)
    {
        var sb = new StringBuilder();
        sb.AppendLine("===== RELATÓRIO DE EVENTOS (EAPlus) =====");
        sb.AppendLine($"Gerado em: {DateTime.Now:g}");
        if (r.DataInicio != null || r.DataFim != null)
            sb.AppendLine($"Período: {r.DataInicio?.ToShortDateString() ?? "-"} a {r.DataFim?.ToShortDateString() ?? "-"}");
        sb.AppendLine();
        sb.AppendLine($"Total de eventos......: {r.TotalEventos}");
        sb.AppendLine($"Total de inscrições...: {r.TotalInscricoes}");
        sb.AppendLine($"Total na fila.........: {r.TotalNaFila}");
        sb.AppendLine($"Inscrições no período.: {r.InscricoesNoPeriodo}");
        sb.AppendLine();
        sb.AppendLine("Ocupação por evento:");
        foreach (var ev in r.Eventos)
            sb.AppendLine($"  - {ev.Nome} ({ev.Categoria}): {ev.Ocupadas}/{ev.Max} vagas");

        using var dlg = new SaveFileDialog { Filter = "Arquivo de texto|*.txt", FileName = "relatorio.txt" };
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("Relatório exportado para:\n" + dlg.FileName, "Exportação");
        }
    }
}
