using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>Montagem de um novo pedido de compra (N:N Pedido-Produto).</summary>
    public class FrmNovoPedidoCompra : Form
    {
        private readonly FornecedorDAO _fornecedorDao = new();
        private readonly ProdutoDAO _produtoDao = new();
        private readonly PedidoCompraDAO _dao = new();
        private readonly BindingList<ItemPedidoCompra> _itens = new();

        private readonly ComboBox _cmbFornecedor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, Margin = new Padding(6, 6, 6, 0) };
        private readonly ComboBox _cmbProduto = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280, Margin = new Padding(6, 6, 6, 0) };
        private readonly NumericUpDown _numQtd = new() { Minimum = 1, Maximum = 100000, Value = 10, Width = 80, Margin = new Padding(6, 6, 6, 0) };
        private readonly TextBox _txtCusto = new() { Width = 90, TextAlign = HorizontalAlignment.Right, Margin = new Padding(6, 6, 6, 0) };
        private readonly TextBox _txtObs = new() { Width = 500, MaxLength = 255, Margin = new Padding(6, 6, 6, 0) };
        private readonly DataGridView _grid = Tema.Grid();
        private readonly Label _lblTotal = new() { AutoSize = true, Font = Tema.FonteTitulo, ForeColor = Tema.Sucesso, Margin = new Padding(16, 6, 0, 0) };

        public FrmNovoPedidoCompra()
        {
            Text = "Novo Pedido de Compra";
            Size = new Size(1000, 600);
            Tema.Aplicar(this);

            var linha1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(6, 2, 6, 0) };
            linha1.Controls.AddRange(new Control[] { Tema.Rotulo("Fornecedor *:"), _cmbFornecedor, Tema.Rotulo("Observação:"), _txtObs });

            var linha2 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 2, 6, 0) };
            var btnAdd = Tema.Botao("Adicionar", Tema.Primaria, 100);
            var btnRem = Tema.Botao("Remover", Tema.Perigo, 100);
            linha2.Controls.AddRange(new Control[] { Tema.Rotulo("Produto:"), _cmbProduto, Tema.Rotulo("Qtd:"), _numQtd,
                Tema.Rotulo("Custo unit.:"), _txtCusto, btnAdd, btnRem });
            btnAdd.Click += (s, e) => Adicionar();
            btnRem.Click += (s, e) => { if (_grid.CurrentRow?.DataBoundItem is ItemPedidoCompra i) _itens.Remove(i); };

            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(6), BackColor = Tema.Painel };
            var btnSalvar = Tema.Botao("Salvar pedido", Tema.Sucesso, 150);
            rodape.Controls.AddRange(new Control[] { btnSalvar, _lblTotal });
            btnSalvar.Click += (s, e) => Salvar();

            Tema.DefinirColunas(_grid, "Produto", "Quantidade", "CustoUnitario", "Subtotal");
            _grid.DataSource = _itens;
            _itens.ListChanged += (s, e) => _lblTotal.Text = "Total: " + _itens.Sum(i => i.Subtotal).ToString("C2");
            var painelGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            painelGrid.Controls.Add(_grid);

            Controls.Add(painelGrid);
            Controls.Add(linha2);
            Controls.Add(linha1);
            Controls.Add(Tema.Titulo("Novo Pedido de Compra"));
            Controls.Add(rodape);
            painelGrid.BringToFront();

            // sugere o custo cadastrado no vínculo produto-fornecedor (ou o custo atual)
            _cmbProduto.SelectedIndexChanged += (s, e) => SugerirCusto();
            _cmbFornecedor.SelectedIndexChanged += (s, e) => SugerirCusto();

            Load += (s, e) =>
            {
                try
                {
                    _cmbFornecedor.DataSource = _fornecedorDao.Listar(somenteAtivos: true);
                    _cmbProduto.DataSource = _produtoDao.Listar(somenteAtivos: true);
                    _cmbProduto.DisplayMember = "Nome";
                    _lblTotal.Text = "Total: R$ 0,00";
                    SugerirCusto();
                }
                catch (Exception ex) { Mensagem.Erro(ex); }
            };
        }

        private void SugerirCusto()
        {
            if (_cmbProduto.SelectedItem is not Produto p) return;
            try
            {
                decimal custo = p.PrecoCusto;
                if (_cmbFornecedor.SelectedItem is Fornecedor f)
                {
                    var vinculo = _fornecedorDao.ListarPorProduto(p.IdProduto).FirstOrDefault(v => v.IdFornecedor == f.IdFornecedor);
                    if (vinculo != null) custo = vinculo.PrecoCompra;
                }
                _txtCusto.Text = Validador.Texto(custo);
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void Adicionar()
        {
            try
            {
                if (_cmbProduto.SelectedItem is not Produto p) throw new RegraNegocioException("Selecione o produto.");
                decimal custo = Validador.Decimal(_txtCusto.Text, "Custo unitário", permiteZero: false);
                var existente = _itens.FirstOrDefault(i => i.IdProduto == p.IdProduto);
                if (existente != null)
                {
                    existente.Quantidade += (int)_numQtd.Value;
                    existente.CustoUnitario = custo;
                    _itens.ResetBindings();
                }
                else
                {
                    _itens.Add(new ItemPedidoCompra { IdProduto = p.IdProduto, Produto = p.Nome, Quantidade = (int)_numQtd.Value, CustoUnitario = custo });
                }
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void Salvar()
        {
            try
            {
                if (_cmbFornecedor.SelectedItem is not Fornecedor f) throw new RegraNegocioException("Selecione o fornecedor.");
                var pedido = new PedidoCompra
                {
                    IdFornecedor = f.IdFornecedor,
                    IdUsuario = Sessao.IdUsuario,
                    Observacao = Validador.NuloSeVazio(_txtObs.Text),
                    Itens = _itens.ToList()
                };
                int id = _dao.Inserir(pedido);
                Mensagem.Info($"Pedido #{id} registrado com sucesso.");
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }
    }
}
