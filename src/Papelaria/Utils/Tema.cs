namespace Papelaria.Utils
{
    /// <summary>
    /// Tema visual personalizado do sistema e helpers para montar telas
    /// de forma padronizada (cores, fontes, botões, grids e campos).
    /// </summary>
    public static class Tema
    {
        public static readonly Color Primaria = Color.FromArgb(37, 99, 235);
        public static readonly Color PrimariaEscura = Color.FromArgb(30, 64, 175);
        public static readonly Color Sucesso = Color.FromArgb(22, 163, 74);
        public static readonly Color Perigo = Color.FromArgb(220, 38, 38);
        public static readonly Color Alerta = Color.FromArgb(217, 119, 6);
        public static readonly Color Neutro = Color.FromArgb(100, 116, 139);
        public static readonly Color Fundo = Color.FromArgb(241, 245, 249);
        public static readonly Color Painel = Color.White;
        public static readonly Color Texto = Color.FromArgb(15, 23, 42);
        public static readonly Color MenuFundo = Color.FromArgb(15, 23, 42);

        public static readonly Font Fonte = new("Segoe UI", 9.75f);
        public static readonly Font FonteNegrito = new("Segoe UI", 9.75f, FontStyle.Bold);
        public static readonly Font FonteTitulo = new("Segoe UI Semibold", 16f);
        public static readonly Font FonteGrande = new("Segoe UI Semibold", 20f);

        /// <summary>Aplica o tema padrão a um formulário.</summary>
        public static void Aplicar(Form form)
        {
            form.BackColor = Fundo;
            form.Font = Fonte;
            form.ForeColor = Texto;
            form.StartPosition = FormStartPosition.CenterScreen;
        }

        public static Button Botao(string texto, Color cor, int largura = 110)
        {
            var b = new Button
            {
                Text = texto,
                BackColor = cor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = FonteNegrito,
                Width = largura,
                Height = 34,
                Cursor = Cursors.Hand,
                Margin = new Padding(4)
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        public static DataGridView Grid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Painel,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 34,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = PrimariaEscura;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = FonteNegrito;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(191, 219, 254);
            g.DefaultCellStyle.SelectionForeColor = Texto;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            g.RowTemplate.Height = 28;
            g.DataBindingComplete += (s, e) => AutoFormatar(g);
            return g;
        }

        // Nome de exibição para as propriedades/colunas mais comuns
        private static readonly Dictionary<string, string> Cabecalhos = new()
        {
            ["IdCliente"] = "Cód.", ["IdProduto"] = "Cód.", ["IdCategoria"] = "Cód.", ["IdFornecedor"] = "Cód.",
            ["IdUsuario"] = "Cód.", ["IdVenda"] = "Venda", ["IdPedido"] = "Pedido", ["IdPromocao"] = "Cód.",
            ["IdMovimentacao"] = "Cód.", ["CpfCnpj"] = "CPF/CNPJ", ["Uf"] = "UF", ["Email"] = "E-mail",
            ["Endereco"] = "Endereço", ["Descricao"] = "Descrição", ["CodigoBarras"] = "Cód. Barras",
            ["PrecoCusto"] = "Custo", ["PrecoVenda"] = "Preço", ["PrecoFinal"] = "Preço Final",
            ["DescontoPromocao"] = "Promo %", ["EstoqueMinimo"] = "Mínimo", ["Minimo"] = "Mínimo",
            ["Localizacao"] = "Local", ["Quantidade"] = "Qtd", ["Qtd"] = "Qtd", ["RazaoSocial"] = "Razão Social",
            ["NomeFantasia"] = "Nome Fantasia", ["DataVenda"] = "Data", ["FormaPagamento"] = "Pagamento",
            ["ValorTotal"] = "Total", ["DataPedido"] = "Data", ["DataRecebimento"] = "Recebido em",
            ["Observacao"] = "Observação", ["DataMovimentacao"] = "Data", ["Usuario"] = "Usuário",
            ["DataInicio"] = "Início", ["DataFim"] = "Fim", ["PercentualDesconto"] = "Desconto %",
            ["PrecoPromocional"] = "Preço Promo", ["PrecoUnitario"] = "Preço Unit.", ["PrecoTabela"] = "Preço Tabela",
            ["DescontoItem"] = "Desconto", ["CustoUnitario"] = "Custo Unit.", ["QtdVendas"] = "Nº Vendas",
            ["QtdVendida"] = "Qtd Vendida", ["TicketMedio"] = "Ticket Médio", ["LucroBruto"] = "Lucro Bruto",
            ["PrecoCompra"] = "Preço Compra", ["PrazoEntrega"] = "Prazo (dias)", ["DataHora"] = "Data/Hora",
            ["Acao"] = "Ação", ["Codigo"] = "Cód.", ["Ativa"] = "Ativa", ["Vigente"] = "Vigente"
        };

        /// <summary>Aplica cabeçalhos amigáveis e formatos (moeda, data, percentual) conforme o tipo da coluna.</summary>
        public static void AutoFormatar(DataGridView g)
        {
            foreach (DataGridViewColumn c in g.Columns)
            {
                string nome = c.DataPropertyName ?? c.Name;
                if (Cabecalhos.TryGetValue(nome, out var titulo)) c.HeaderText = titulo;

                // colunas de texto longas ganham mais espaço; códigos e flags, menos
                if (nome is "Nome" or "Produto" or "RazaoSocial" or "Descricao" or "Motivo" or "Detalhes" or "Cliente" or "Fornecedor" or "Endereco")
                    c.FillWeight = 220;
                else if (nome.StartsWith("Id") || nome is "Codigo" or "Uf" or "Unidade" or "Ativo" or "Ativa" or "Vigente")
                    c.FillWeight = 55;

                var tipo = Nullable.GetUnderlyingType(c.ValueType ?? typeof(object)) ?? c.ValueType;
                if (tipo == typeof(decimal) || tipo == typeof(double))
                {
                    bool percentual = nome.Contains("Percentual") || nome == "DescontoPromocao";
                    bool quantidade = nome.StartsWith("Qtd") || nome == "Quantidade"; // SUM() do MySQL retorna DECIMAL
                    c.DefaultCellStyle.Format = percentual ? "0.##'%'" : quantidade ? "N0" : "C2";
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (tipo == typeof(DateTime))
                {
                    bool soData = nome is "Data" or "DataInicio" or "DataFim";
                    c.DefaultCellStyle.Format = soData ? "dd/MM/yyyy" : "dd/MM/yyyy HH:mm";
                }
                else if (tipo == typeof(int) || tipo == typeof(long))
                {
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        /// <summary>Mostra apenas as colunas informadas, na ordem informada.</summary>
        public static void DefinirColunas(DataGridView g, params string[] colunas)
        {
            g.DataBindingComplete += (s, e) =>
            {
                foreach (DataGridViewColumn c in g.Columns) c.Visible = false;
                for (int i = 0; i < colunas.Length; i++)
                    if (g.Columns.Contains(colunas[i]))
                    {
                        g.Columns[colunas[i]].Visible = true;
                        g.Columns[colunas[i]].DisplayIndex = i;
                    }
            };
        }

        public static Label Rotulo(string texto, bool negrito = false) => new()
        {
            Text = texto,
            AutoSize = true,
            Font = negrito ? FonteNegrito : Fonte,
            Margin = new Padding(6, 9, 2, 0)
        };

        public static Label Titulo(string texto)
        {
            return new Label
            {
                Text = texto,
                Font = FonteTitulo,
                ForeColor = PrimariaEscura,
                Dock = DockStyle.Top,
                Height = 44,
                Padding = new Padding(12, 8, 0, 0)
            };
        }

        /// <summary>Cria um painel com rótulo acima do controle (usado nos formulários de cadastro).</summary>
        public static Panel Campo(string rotulo, Control controle, int largura)
        {
            var p = new Panel { Width = largura, Height = 54, Margin = new Padding(6, 2, 6, 2) };
            var l = new Label { Text = rotulo, Dock = DockStyle.Top, Height = 20, ForeColor = Neutro };
            controle.Dock = DockStyle.Top;
            p.Controls.Add(controle);
            p.Controls.Add(l);
            return p;
        }

        /// <summary>Formata as colunas monetárias de um grid.</summary>
        public static void FormatarMoeda(DataGridView grid, params string[] colunas)
        {
            foreach (var c in colunas)
                if (grid.Columns.Contains(c))
                {
                    grid.Columns[c].DefaultCellStyle.Format = "C2";
                    grid.Columns[c].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
        }

        public static void OcultarColunas(DataGridView grid, params string[] colunas)
        {
            foreach (var c in colunas)
                if (grid.Columns.Contains(c)) grid.Columns[c].Visible = false;
        }
    }
}
