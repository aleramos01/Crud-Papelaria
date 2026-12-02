using Papelaria.Controls;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>
    /// Tela principal: menu lateral (respeitando as permissões do perfil)
    /// e dashboard com indicadores, gráfico de vendas e alertas de estoque.
    /// </summary>
    public class FrmPrincipal : Form
    {
        private readonly DashboardDAO _dashboardDao = new();
        private readonly EstoqueDAO _estoqueDao = new();

        private readonly FlowLayoutPanel _cards = new() { Dock = DockStyle.Top, Height = 120, Padding = new Padding(4), WrapContents = false };
        private readonly GraficoBarras _grafico = new() { Dock = DockStyle.Fill, Titulo = "Vendas dos últimos 7 dias" };
        private readonly DataGridView _gridTop = Tema.Grid();
        private readonly DataGridView _gridBaixo = Tema.Grid();
        private readonly Label _lblRelogio = new() { AutoSize = true, ForeColor = Tema.Neutro, Dock = DockStyle.Right, Padding = new Padding(0, 14, 16, 0) };

        /// <summary>Indica que o usuário pediu para sair e voltar à tela de login.</summary>
        public bool TrocarUsuario { get; private set; }

        public FrmPrincipal()
        {
            Text = "Papelaria - Sistema de Gestão";
            Size = new Size(1280, 800);
            MinimumSize = new Size(1100, 700);
            WindowState = FormWindowState.Maximized;
            Tema.Aplicar(this);

            var conteudo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            conteudo.Controls.Add(CriarCorpoDashboard());
            conteudo.Controls.Add(_cards);

            var cabecalho = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Tema.Painel };
            cabecalho.Controls.Add(new Label
            {
                Text = $"Olá, {Sessao.UsuarioLogado.Nome}  •  Perfil: {Sessao.UsuarioLogado.Perfil}",
                Font = Tema.FonteTitulo, ForeColor = Tema.Texto, AutoSize = true, Location = new Point(14, 10)
            });
            cabecalho.Controls.Add(_lblRelogio);
            var relogio = new System.Windows.Forms.Timer { Interval = 1000, Enabled = true };
            relogio.Tick += (s, e) => _lblRelogio.Text = DateTime.Now.ToString("dddd, dd/MM/yyyy  HH:mm:ss");

            Controls.Add(conteudo);
            Controls.Add(cabecalho);
            Controls.Add(CriarMenu());
            conteudo.BringToFront();

            Load += (s, e) => AtualizarDashboard();
        }

        // ------------------------------- MENU -------------------------------

        private Control CriarMenu()
        {
            var menu = new FlowLayoutPanel
            {
                Dock = DockStyle.Left, Width = 230, BackColor = Tema.MenuFundo,
                FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 0, 0, 10)
            };
            menu.Controls.Add(new Label
            {
                Text = "Papelaria", ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 16f),
                Size = new Size(230, 60), TextAlign = ContentAlignment.MiddleCenter
            });

            bool admin = Sessao.EhAdmin, vende = Sessao.PodeVender, estoque = Sessao.PodeGerenciarEstoque;

            Secao(menu, "OPERAÇÕES");
            Item(menu, "Nova venda", vende, () => new FrmVenda());
            Item(menu, "Histórico de vendas", true, () => new FrmHistoricoVendas());
            Item(menu, "Controle de estoque", true, () => new FrmEstoque());
            Item(menu, "Pedidos de compra", estoque, () => new FrmPedidosCompra());

            Secao(menu, "CADASTROS");
            Item(menu, "Clientes", vende, () => new FrmClientes());
            Item(menu, "Produtos", estoque, () => new FrmProdutos());
            Item(menu, "Categorias", estoque, () => new FrmCategorias());
            Item(menu, "Fornecedores", estoque, () => new FrmFornecedores());
            Item(menu, "Promoções", admin, () => new FrmPromocoes());
            Item(menu, "Usuários", admin, () => new FrmUsuarios());

            Secao(menu, "RELATÓRIOS");
            Item(menu, "Relatório de vendas", admin || vende, () => new FrmRelatorioVendas());
            Item(menu, "Estoque baixo", true, () => new FrmEstoque().SomenteEstoqueBaixo());
            Item(menu, "Auditoria", admin, () => new FrmAuditoria());

            Secao(menu, "");
            var sair = Item(menu, "Sair / trocar usuário", true, null);
            sair.Click += (s, e) => { TrocarUsuario = true; Close(); };
            return menu;
        }

        private static void Secao(Control menu, string texto) =>
            menu.Controls.Add(new Label
            {
                Text = texto, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Size = new Size(220, 28), Padding = new Padding(14, 10, 0, 0)
            });

        /// <summary>Cria um item de menu. Itens sem permissão ficam desabilitados.</summary>
        private Button Item(Control menu, string texto, bool permitido, Func<Form> criarTela)
        {
            var b = new Button
            {
                Text = texto, TextAlign = ContentAlignment.MiddleLeft, Size = new Size(226, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Tema.MenuFundo,
                Font = new Font("Segoe UI", 10f), Cursor = Cursors.Hand, Margin = new Padding(2, 1, 2, 1),
                Padding = new Padding(12, 0, 0, 0), Enabled = permitido
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Tema.PrimariaEscura;
            if (!permitido) b.ForeColor = Color.FromArgb(71, 85, 105);
            if (criarTela != null)
                b.Click += (s, e) =>
                {
                    try
                    {
                        using var frm = criarTela();
                        frm.ShowDialog(this);
                    }
                    catch (Exception ex) { Mensagem.Erro(ex); }
                    AtualizarDashboard();
                };
            menu.Controls.Add(b);
            return b;
        }

        // ----------------------------- DASHBOARD -----------------------------

        private Control CriarCorpoDashboard()
        {
            var tabela = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 8, 0, 0) };
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            tabela.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            tabela.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

            var painelGrafico = Cartao(null, _grafico);
            tabela.Controls.Add(painelGrafico, 0, 0);
            tabela.SetColumnSpan(painelGrafico, 2);
            tabela.Controls.Add(Cartao("Top 5 produtos (últimos 30 dias)", _gridTop), 0, 1);
            tabela.Controls.Add(Cartao("Produtos com estoque baixo", _gridBaixo), 1, 1);

            _gridBaixo.DefaultCellStyle.ForeColor = Tema.Perigo;
            _gridBaixo.CellDoubleClick += (s, e) =>
            {
                using var frm = new FrmEstoque().SomenteEstoqueBaixo();
                frm.ShowDialog(this);
                AtualizarDashboard();
            };
            return tabela;
        }

        private static Panel Cartao(string titulo, Control conteudo)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Painel, Padding = new Padding(10), Margin = new Padding(4) };
            conteudo.Dock = DockStyle.Fill;
            p.Controls.Add(conteudo);
            if (titulo != null)
                p.Controls.Add(new Label { Text = titulo, Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI Semibold", 11f) });
            return p;
        }

        private static Panel Indicador(string titulo, string valor, string detalhe, Color cor)
        {
            var p = new Panel { Size = new Size(208, 104), BackColor = Tema.Painel, Margin = new Padding(4) };
            p.Controls.Add(new Label { Text = detalhe, ForeColor = Tema.Neutro, Font = new Font("Segoe UI", 8.5f), Location = new Point(16, 76), AutoSize = true });
            p.Controls.Add(new Label { Text = valor, ForeColor = cor, Font = Tema.FonteGrande, Location = new Point(14, 32), AutoSize = true });
            p.Controls.Add(new Label { Text = titulo, ForeColor = Tema.Neutro, Font = Tema.FonteNegrito, Location = new Point(16, 10), AutoSize = true });
            p.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 5, BackColor = cor });
            return p;
        }

        private void AtualizarDashboard()
        {
            try
            {
                var ind = _dashboardDao.ObterIndicadores();
                _cards.SuspendLayout();
                _cards.Controls.Clear();
                _cards.Controls.Add(Indicador("Vendas hoje", ind.VendasHoje.ToString("C2"), $"{ind.QtdVendasHoje} venda(s)", Tema.Sucesso));
                _cards.Controls.Add(Indicador("Vendas no mês", ind.VendasMes.ToString("C2"), $"Ticket médio {ind.TicketMedioMes:C2}", Tema.Primaria));
                _cards.Controls.Add(Indicador("Estoque baixo", ind.EstoqueBaixo.ToString(), $"de {ind.ProdutosAtivos} produtos ativos",
                                              ind.EstoqueBaixo > 0 ? Tema.Perigo : Tema.Sucesso));
                _cards.Controls.Add(Indicador("Clientes", ind.Clientes.ToString(), "cadastrados ativos", Tema.PrimariaEscura));
                _cards.Controls.Add(Indicador("Pedidos abertos", ind.PedidosAbertos.ToString(), "aguardando recebimento", Tema.Alerta));
                _cards.ResumeLayout();

                _grafico.DefinirDados(_dashboardDao.VendasUltimosDias(7)
                    .Select(d => (d.dia.ToString("ddd dd/MM"), d.total)));
                _gridTop.DataSource = _dashboardDao.TopProdutos();
                _gridBaixo.DataSource = _estoqueDao.ListarEstoqueBaixo();
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }
    }
}
