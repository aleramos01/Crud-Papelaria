using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>Gerencia o relacionamento N:N entre um produto e seus fornecedores.</summary>
    public class FrmProdutoFornecedores : Form
    {
        private readonly int _idProduto;
        private readonly FornecedorDAO _dao = new();
        private readonly DataGridView _grid = Tema.Grid();
        private readonly ComboBox _cmbFornecedor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240, Margin = new Padding(6, 6, 6, 0) };
        private readonly TextBox _txtPreco = new() { Width = 90, TextAlign = HorizontalAlignment.Right, Margin = new Padding(6, 6, 6, 0) };
        private readonly NumericUpDown _numPrazo = new() { Width = 60, Maximum = 365, Value = 7, Margin = new Padding(6, 6, 6, 0) };

        public FrmProdutoFornecedores(int idProduto, string nomeProduto)
        {
            _idProduto = idProduto;
            Text = "Fornecedores do produto";
            Size = new Size(820, 480);
            Tema.Aplicar(this);

            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(6) };
            var btnVincular = Tema.Botao("Vincular", Tema.Sucesso, 100);
            var btnRemover = Tema.Botao("Remover", Tema.Perigo, 100);
            barra.Controls.AddRange(new Control[]
            {
                Tema.Rotulo("Fornecedor:"), _cmbFornecedor, Tema.Rotulo("Preço compra:"), _txtPreco,
                Tema.Rotulo("Prazo (dias):"), _numPrazo, btnVincular, btnRemover
            });

            var painelGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            painelGrid.Controls.Add(_grid);
            Controls.Add(painelGrid);
            Controls.Add(barra);
            Controls.Add(Tema.Titulo("Fornecedores de: " + nomeProduto));
            painelGrid.BringToFront();

            Tema.DefinirColunas(_grid, "Fornecedor", "PrecoCompra", "PrazoEntrega");
            btnVincular.Click += (s, e) => Vincular();
            btnRemover.Click += (s, e) => Remover();

            Load += (s, e) =>
            {
                try
                {
                    _cmbFornecedor.DataSource = _dao.Listar(somenteAtivos: true);
                    Carregar();
                }
                catch (Exception ex) { Mensagem.Erro(ex); }
            };
        }

        private void Carregar() => _grid.DataSource = _dao.ListarPorProduto(_idProduto);

        private void Vincular()
        {
            try
            {
                if (_cmbFornecedor.SelectedItem is not Fornecedor f)
                    throw new RegraNegocioException("Selecione um fornecedor.");
                _dao.Vincular(new ProdutoFornecedor
                {
                    IdProduto = _idProduto,
                    IdFornecedor = f.IdFornecedor,
                    PrecoCompra = Validador.Decimal(_txtPreco.Text, "Preço de compra"),
                    PrazoEntrega = (int)_numPrazo.Value
                });
                _txtPreco.Clear();
                Carregar();
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void Remover()
        {
            if (_grid.CurrentRow?.DataBoundItem is not ProdutoFornecedor pf) return;
            if (!Mensagem.Confirmar($"Remover o vínculo com {pf.Fornecedor}?")) return;
            try
            {
                _dao.Desvincular(pf.IdProduto, pf.IdFornecedor);
                Carregar();
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }
    }
}
