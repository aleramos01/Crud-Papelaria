using System.Drawing.Drawing2D;
using Papelaria.Utils;

namespace Papelaria.Controls
{
    /// <summary>
    /// Controle simples de gráfico de barras desenhado com GDI+.
    /// (.NET 8 não inclui o antigo System.Windows.Forms.DataVisualization.)
    /// </summary>
    public class GraficoBarras : Control
    {
        private List<(string rotulo, decimal valor)> _dados = new();

        public string Titulo { get; set; } = "";
        public Color CorBarra { get; set; } = Tema.Primaria;
        public bool FormatoMoeda { get; set; } = true;

        public GraficoBarras()
        {
            DoubleBuffered = true;
            BackColor = Tema.Painel;
            ResizeRedraw = true;
            Font = Tema.Fonte;
        }

        public void DefinirDados(IEnumerable<(string rotulo, decimal valor)> dados)
        {
            _dados = dados.ToList();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using var fonteTitulo = new Font("Segoe UI Semibold", 11f);
            using var fontePequena = new Font("Segoe UI", 8f);
            using var pincelTexto = new SolidBrush(Tema.Texto);
            using var pincelNeutro = new SolidBrush(Tema.Neutro);

            g.DrawString(Titulo, fonteTitulo, pincelTexto, 10, 8);

            if (_dados.Count == 0)
            {
                g.DrawString("Sem dados no período.", Font, pincelNeutro, 10, 40);
                return;
            }

            int topo = 52, base_ = Height - 34, esquerda = 12, direita = Width - 12;
            int alturaUtil = Math.Max(10, base_ - topo);
            decimal max = Math.Max(1m, _dados.Max(d => d.valor));
            float larguraSlot = (direita - esquerda) / (float)_dados.Count;
            float larguraBarra = Math.Min(56f, larguraSlot * 0.62f);

            using var linha = new Pen(Color.FromArgb(226, 232, 240));
            g.DrawLine(linha, esquerda, base_, direita, base_);

            using var pincelBarra = new SolidBrush(CorBarra);
            var centro = new StringFormat { Alignment = StringAlignment.Center };

            for (int i = 0; i < _dados.Count; i++)
            {
                var (rotulo, valor) = _dados[i];
                float altura = (float)(valor / max) * alturaUtil;
                float x = esquerda + i * larguraSlot + (larguraSlot - larguraBarra) / 2;
                float y = base_ - altura;

                if (altura > 0)
                {
                    using var caminho = RetanguloArredondado(new RectangleF(x, y, larguraBarra, altura), 4);
                    g.FillPath(pincelBarra, caminho);
                }

                string texto = FormatoMoeda ? valor.ToString("C0") : valor.ToString("N0");
                var slot = new RectangleF(esquerda + i * larguraSlot, y - 17, larguraSlot, 16);
                g.DrawString(texto, fontePequena, pincelTexto, slot, centro);
                g.DrawString(rotulo, fontePequena, pincelNeutro,
                             new RectangleF(esquerda + i * larguraSlot, base_ + 4, larguraSlot, 28), centro);
            }
        }

        private static GraphicsPath RetanguloArredondado(RectangleF r, float raio)
        {
            var p = new GraphicsPath();
            raio = Math.Min(raio, Math.Min(r.Width, r.Height) / 2);
            if (raio < 1) { p.AddRectangle(r); return p; }
            float d = raio * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, r.Y + raio, r.Right, r.Bottom);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }
    }
}
