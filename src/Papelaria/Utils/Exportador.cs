using System.Data;
using System.Globalization;
using System.Text;

namespace Papelaria.Utils
{
    /// <summary>
    /// Exporta o conteúdo visível de um DataGridView para Excel (CSV) e PDF.
    /// O PDF é gerado sem bibliotecas externas (PDF 1.4 com fonte Courier padrão).
    /// </summary>
    public static class Exportador
    {
        private static readonly CultureInfo Br = new("pt-BR");

        /// <summary>Lê as colunas visíveis e os valores já formatados do grid.</summary>
        private static (List<string> cab, List<List<string>> linhas) Extrair(DataGridView grid)
        {
            var colunas = grid.Columns.Cast<DataGridViewColumn>()
                              .Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
            var cab = colunas.Select(c => c.HeaderText).ToList();
            var linhas = new List<List<string>>();
            foreach (DataGridViewRow r in grid.Rows)
                linhas.Add(colunas.Select(c => r.Cells[c.Index].FormattedValue?.ToString() ?? "").ToList());
            return (cab, linhas);
        }

        /// <summary>CSV com separador ";" e BOM UTF-8 — abre corretamente no Excel em português.</summary>
        public static void ParaExcel(DataGridView grid, string titulo)
        {
            using var dlg = new SaveFileDialog
            {
                Filter = "Planilha Excel (CSV)|*.csv",
                FileName = $"{titulo}_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            var (cab, linhas) = Extrair(grid);
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(";", cab.Select(Escapar)));
            foreach (var l in linhas) sb.AppendLine(string.Join(";", l.Select(Escapar)));
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            Mensagem.Info("Arquivo exportado com sucesso:\n" + dlg.FileName);

            static string Escapar(string v) =>
                v.Contains(';') || v.Contains('"') ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
        }

        public static void ParaPdf(DataGridView grid, string titulo, string subtitulo = "")
        {
            using var dlg = new SaveFileDialog
            {
                Filter = "Documento PDF|*.pdf",
                FileName = $"{titulo}_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            var (cab, linhas) = Extrair(grid);
            var texto = MontarTabelaTexto(cab, linhas);
            var cabecalho = new List<string>
            {
                titulo.ToUpper(Br),
                subtitulo,
                $"Emitido em {DateTime.Now:dd/MM/yyyy HH:mm} por {Sessao.UsuarioLogado?.Nome}",
                ""
            };
            GerarPdf(dlg.FileName, cabecalho, texto);
            Mensagem.Info("PDF gerado com sucesso:\n" + dlg.FileName);
        }

        /// <summary>Monta uma tabela em texto monoespaçado, ajustando a largura das colunas.</summary>
        private static List<string> MontarTabelaTexto(List<string> cab, List<List<string>> linhas)
        {
            const int larguraMax = 132; // caracteres por linha em A4 paisagem com Courier 7.5pt
            int n = cab.Count;
            var larg = new int[n];
            for (int i = 0; i < n; i++)
                larg[i] = Math.Max(cab[i].Length, linhas.Count == 0 ? 0 : linhas.Max(l => l[i].Length));

            // reduz a maior coluna até caber na página
            while (larg.Sum() + (n - 1) * 2 > larguraMax && larg.Max() > 6)
                larg[Array.IndexOf(larg, larg.Max())]--;

            string Formatar(List<string> valores) =>
                string.Join("  ", valores.Select((v, i) =>
                {
                    v = v.Length > larg[i] ? v[..(larg[i] - 1)] + "…" : v;
                    bool numero = v.StartsWith("R$") || decimal.TryParse(v.Replace("%", ""), NumberStyles.Any, Br, out _);
                    return numero ? v.PadLeft(larg[i]) : v.PadRight(larg[i]);
                }));

            var resultado = new List<string> { Formatar(cab), new string('-', Math.Min(larguraMax, larg.Sum() + (n - 1) * 2)) };
            resultado.AddRange(linhas.Select(Formatar));
            resultado.Add("");
            resultado.Add($"Total de registros: {linhas.Count}");
            return resultado;
        }

        /// <summary>Escreve um PDF mínimo (várias páginas, A4 paisagem).</summary>
        private static void GerarPdf(string caminho, List<string> cabecalho, List<string> corpo)
        {
            var enc = Encoding.Latin1;
            const int linhasPorPagina = 52; // (510 - 36 de margem) / 9pt de entrelinha
            var paginas = new List<List<string>>();
            for (int i = 0; i < corpo.Count; i += linhasPorPagina)
                paginas.Add(corpo.Skip(i).Take(linhasPorPagina).ToList());
            if (paginas.Count == 0) paginas.Add(new List<string>());

            var objetos = new List<string>();
            // 1: catálogo, 2: páginas, 3: fonte normal, 4: fonte negrito; depois pares (página, conteúdo)
            objetos.Add("<< /Type /Catalog /Pages 2 0 R >>");
            var kids = string.Join(" ", paginas.Select((_, i) => $"{5 + i * 2} 0 R"));
            objetos.Add($"<< /Type /Pages /Kids [{kids}] /Count {paginas.Count} >>");
            objetos.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>");
            objetos.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

            for (int p = 0; p < paginas.Count; p++)
            {
                var sb = new StringBuilder();
                sb.Append("BT /F2 14 Tf 36 560 Td (").Append(Esc(cabecalho[0])).Append(") Tj ET\n");
                sb.Append("BT /F1 9 Tf 36 544 Td (").Append(Esc(cabecalho[1])).Append(") Tj ET\n");
                sb.Append("BT /F1 8 Tf 36 532 Td (").Append(Esc(cabecalho[2])).Append(") Tj ET\n");
                sb.Append("BT /F1 7.5 Tf 9 TL 36 510 Td\n");
                foreach (var l in paginas[p]) sb.Append('(').Append(Esc(l)).Append(") Tj T*\n");
                sb.Append("ET\n");
                sb.Append($"BT /F1 8 Tf 730 20 Td (Pagina {p + 1}/{paginas.Count}) Tj ET\n");
                string conteudo = sb.ToString();

                objetos.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] " +
                            $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {6 + p * 2} 0 R >>");
                objetos.Add($"<< /Length {enc.GetByteCount(conteudo)} >>\nstream\n{conteudo}endstream");
            }

            using var fs = new FileStream(caminho, FileMode.Create);
            var offsets = new List<long>();
            void Escrever(string s) { var b = enc.GetBytes(s); fs.Write(b, 0, b.Length); }

            Escrever("%PDF-1.4\n");
            for (int i = 0; i < objetos.Count; i++)
            {
                offsets.Add(fs.Position);
                Escrever($"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
            }
            long xref = fs.Position;
            Escrever($"xref\n0 {objetos.Count + 1}\n0000000000 65535 f \n");
            foreach (var o in offsets) Escrever($"{o:D10} 00000 n \n");
            Escrever($"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");

            // Escapa caracteres especiais do PDF e troca o que não existe em Latin-1
            static string Esc(string s) => (s ?? "")
                .Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)")
                .Replace("…", "...").Replace(" ", " ").Replace(" ", " ");
        }
    }
}
