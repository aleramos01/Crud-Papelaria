using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>
    /// Formulário base para os CRUDs. Define o layout padrão (pesquisa, grid, campos e botões)
    /// e o fluxo Novo / Salvar / Excluir. As telas concretas apenas sobrescrevem os métodos
    /// de carga, preenchimento, validação e persistência (herança + polimorfismo).
    /// </summary>
    public class FrmCadastroBase : Form
    {
        protected readonly DataGridView Grid = Tema.Grid();
        protected readonly TextBox TxtPesquisa = new() { Width = 260, Margin = new Padding(6, 6, 6, 0) };
        protected readonly FlowLayoutPanel PainelPesquisa = new()
        {
            Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 4, 6, 0), WrapContents = false
        };
        protected readonly FlowLayoutPanel PainelCampos = new()
        {
            Dock = DockStyle.Fill, Padding = new Padding(6), AutoScroll = true, BackColor = Tema.Painel
        };
        protected readonly FlowLayoutPanel PainelBotoes = new()
        {
            Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(6), BackColor = Tema.Painel
        };
        protected readonly Label LblStatus = new()
        {
            AutoSize = true, ForeColor = Tema.Neutro, Margin = new Padding(16, 12, 0, 0)
        };

        protected Button BtnNovo, BtnSalvar, BtnExcluir, BtnPesquisar;

        /// <summary>Id do registro em edição (0 = novo registro).</summary>
        protected int IdAtual;

        public FrmCadastroBase() { }

        /// <summary>Monta o layout. Deve ser chamado no construtor da classe filha.</summary>
        protected void MontarLayout(string titulo, int alturaCampos = 190)
        {
            Text = titulo;
            Size = new Size(1100, 700);
            MinimumSize = new Size(900, 560);
            Tema.Aplicar(this);

            // Barra de pesquisa
            BtnPesquisar = Tema.Botao("Pesquisar", Tema.Primaria, 100);
            PainelPesquisa.Controls.Add(Tema.Rotulo("Pesquisar:"));
            PainelPesquisa.Controls.Add(TxtPesquisa);
            PainelPesquisa.Controls.Add(BtnPesquisar);
            TxtPesquisa.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Carregar(); } };
            BtnPesquisar.Click += (s, e) => Carregar();

            // Área inferior de edição
            var painelEdicao = new Panel { Dock = DockStyle.Bottom, Height = alturaCampos, Padding = new Padding(8, 4, 8, 8) };
            var grupo = new GroupBox { Text = "Dados do registro", Dock = DockStyle.Fill, BackColor = Tema.Painel };
            grupo.Controls.Add(PainelCampos);
            painelEdicao.Controls.Add(grupo);

            BtnNovo = Tema.Botao("Novo", Tema.Neutro);
            BtnSalvar = Tema.Botao("Salvar", Tema.Sucesso);
            BtnExcluir = Tema.Botao("Excluir", Tema.Perigo);
            PainelBotoes.Controls.AddRange(new Control[] { BtnNovo, BtnSalvar, BtnExcluir, LblStatus });
            BtnNovo.Click += (s, e) => Limpar();
            BtnSalvar.Click += (s, e) => ExecutarSalvar();
            BtnExcluir.Click += (s, e) => ExecutarExcluir();

            var painelGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 8, 0) };
            painelGrid.Controls.Add(Grid);
            Grid.CellClick += (s, e) => { if (e.RowIndex >= 0) SelecionarLinha(); };
            Grid.KeyUp += (s, e) => { if (e.KeyCode is Keys.Up or Keys.Down) SelecionarLinha(); };

            Controls.Add(painelGrid);
            Controls.Add(PainelPesquisa);
            Controls.Add(Tema.Titulo(titulo));
            Controls.Add(painelEdicao);
            Controls.Add(PainelBotoes);
            painelGrid.BringToFront(); // o grid ocupa o espaço restante

            Load += (s, e) =>
            {
                try
                {
                    CarregarAuxiliares();
                    Carregar();
                    Limpar();
                }
                catch (Exception ex) { Mensagem.Erro(ex); }
            };
        }

        /// <summary>Adiciona um campo com rótulo ao painel de edição.</summary>
        protected T AdicionarCampo<T>(string rotulo, T controle, int largura = 220) where T : Control
        {
            PainelCampos.Controls.Add(Tema.Campo(rotulo, controle, largura));
            return controle;
        }

        protected void Carregar()
        {
            try
            {
                CarregarDados(TxtPesquisa.Text.Trim());
                LblStatus.Text = $"{Grid.Rows.Count} registro(s)";
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void SelecionarLinha()
        {
            if (Grid.CurrentRow?.DataBoundItem == null) return;
            try { PreencherCampos(Grid.CurrentRow.DataBoundItem); }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        protected void Limpar()
        {
            IdAtual = 0;
            LimparCampos();
            Grid.ClearSelection();
            BtnExcluir.Enabled = false;
        }

        private void ExecutarSalvar()
        {
            try
            {
                bool novo = IdAtual == 0;
                Salvar();
                Carregar();
                Limpar();
                LblStatus.Text = novo ? "Registro incluído com sucesso." : "Registro alterado com sucesso.";
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void ExecutarExcluir()
        {
            if (IdAtual == 0) return;
            if (!Mensagem.Confirmar("Deseja realmente excluir o registro selecionado?")) return;
            try
            {
                Excluir(IdAtual);
                Carregar();
                Limpar();
                LblStatus.Text = "Registro excluído.";
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        /// <summary>Marca o registro como em edição (habilita Excluir).</summary>
        protected void EditarRegistro(int id)
        {
            IdAtual = id;
            BtnExcluir.Enabled = true;
        }

        // --------- Pontos de extensão (sobrescritos pelas telas concretas) ---------
        protected virtual void CarregarAuxiliares() { }
        protected virtual void CarregarDados(string filtro) { }
        protected virtual void PreencherCampos(object item) { }
        protected virtual void LimparCampos() { }
        protected virtual void Salvar() { }
        protected virtual void Excluir(int id) { }
    }
}
