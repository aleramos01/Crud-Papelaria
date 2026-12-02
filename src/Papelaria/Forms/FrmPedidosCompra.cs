using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>Pedidos de compra a fornecedores. O recebimento dá entrada automática no estoque.</summary>
    public class FrmPedidosCompra : Form
    {
        private readonly PedidoCompraDAO _dao = new();
        private readonly DataGridView _gridPedidos = Tema.Grid();
        private readonly DataGridView _gridItens = Tema.Grid();
        private readonly ComboBox _cmbStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130, Margin = new Padding(6, 6, 6, 0) };

        public FrmPedidosCompra()
        {
            Text = "Pedidos de Compra";
            Size = new Size(1100, 700);
            Tema.Aplicar(this);

            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 4, 6, 0) };
            _cmbStatus.Items.AddRange(new object[] { "(Todos)", "ABERTO", "RECEBIDO", "CANCELADO" });
            _cmbStatus.SelectedIndex = 0;
            _cmbStatus.SelectedIndexChanged += (s, e) => Carregar();
            barra.Controls.AddRange(new Control[] { Tema.Rotulo("Status:"), _cmbStatus });

            var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(6), BackColor = Tema.Painel };
            var btnNovo = Tema.Botao("Novo pedido", Tema.Primaria, 130);
            var btnReceber = Tema.Botao("Receber pedido", Tema.Sucesso, 150);
            var btnCancelar = Tema.Botao("Cancelar pedido", Tema.Perigo, 150);
            botoes.Controls.AddRange(new Control[] { btnNovo, btnReceber, btnCancelar });
            btnNovo.Click += (s, e) =>
            {
                using var frm = new FrmNovoPedidoCompra();
                if (frm.ShowDialog(this) == DialogResult.OK) Carregar();
            };
            btnReceber.Click += (s, e) => Receber();
            btnCancelar.Click += (s, e) => Cancelar();

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            split.Panel1.Padding = new Padding(8, 0, 8, 4);
            split.Panel2.Padding = new Padding(8, 4, 8, 4);
            split.Panel1.Controls.Add(_gridPedidos);
            split.Panel2.Controls.Add(_gridItens);
            split.Panel2.Controls.Add(new Label { Text = "Itens do pedido selecionado", Dock = DockStyle.Top, Height = 22, Font = Tema.FonteNegrito });
            _gridItens.BringToFront();

            Tema.DefinirColunas(_gridPedidos, "IdPedido", "DataPedido", "Fornecedor", "Usuario", "Status", "ValorTotal", "DataRecebimento", "Observacao");
            _gridPedidos.SelectionChanged += (s, e) =>
            {
                try
                {
                    _gridItens.DataSource = _gridPedidos.CurrentRow?.DataBoundItem is PedidoCompra p ? _dao.ListarItens(p.IdPedido) : null;
                }
                catch (Exception ex) { Mensagem.Erro(ex); }
            };

            Controls.Add(split);
            Controls.Add(barra);
            Controls.Add(Tema.Titulo("Pedidos de Compra"));
            Controls.Add(botoes);
            split.BringToFront();

            Load += (s, e) => { split.SplitterDistance = (int)(split.Height * 0.55); Carregar(); };
        }

        private void Carregar()
        {
            try
            {
                string status = _cmbStatus.SelectedIndex > 0 ? _cmbStatus.SelectedItem.ToString() : null;
                _gridPedidos.DataSource = _dao.Listar(status);
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void Receber()
        {
            if (_gridPedidos.CurrentRow?.DataBoundItem is not PedidoCompra p) return;
            if (!Mensagem.Confirmar($"Confirmar o recebimento do pedido #{p.IdPedido}?\nTodos os itens entrarão no estoque.")) return;
            try
            {
                _dao.Receber(p.IdPedido, Sessao.IdUsuario);
                Carregar();
                Mensagem.Info("Pedido recebido. Estoque atualizado.");
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void Cancelar()
        {
            if (_gridPedidos.CurrentRow?.DataBoundItem is not PedidoCompra p) return;
            if (!Mensagem.Confirmar($"Cancelar o pedido #{p.IdPedido}?")) return;
            try
            {
                _dao.Cancelar(p.IdPedido);
                Carregar();
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }
    }
}
