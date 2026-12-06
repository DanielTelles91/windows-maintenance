
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

/**
 *
 * @author Daniel Arantes Telles
 */

namespace Manutenção_Windows.Controls
{
    public class BrowserCleanupSelectionItem
    {
        public string BrowserName { get; set; }
        public string CategoryName { get; set; }
        public long SizeBytes { get; set; }
    }

    public class BrowserCleanupTree : Control
    {
        private const int HeaderHeight = 32;
        private const int ParentHeight = 30;
        private const int ChildHeight = 27;

        private class CategoryNode
        {
            public string Name;
            public bool Checked;
            public long SizeBytes;
            public bool HasSize;
        }

        private class BrowserNode
        {
            public string Name;
            public bool Expanded = false;
            public List<CategoryNode> Categories =
                new List<CategoryNode>();
        }

        private class VisibleRow
        {
            public BrowserNode Browser;
            public CategoryNode Category;
            public bool IsParent;
            public int Y;
        }

        private readonly List<BrowserNode> browsers =
            new List<BrowserNode>();

        private readonly VScrollBar scrollVertical =
            new VScrollBar();

        private int alturaConteudo;
        private int deslocamentoVertical;

        private int LarguraVisivel
        {
            get
            {
                return ClientSize.Width -
                    (scrollVertical.Visible
                        ? scrollVertical.Width
                        : 0);
            }
        }

        public event EventHandler SelectionChanged;

        public BrowserCleanupTree()
        {

            scrollVertical.Visible = false;
            scrollVertical.SmallChange = ChildHeight;

            scrollVertical.ValueChanged += (s, e) =>
            {
                deslocamentoVertical = scrollVertical.Value;
                Invalidate();
            };

            Controls.Add(scrollVertical);

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.White;
            ForeColor = Color.FromArgb(40, 40, 40);
            Font = new Font("Segoe UI", 9F);
            Cursor = Cursors.Default;

            InicializarNavegadores();
        }

        private void InicializarNavegadores()
        {
            browsers.Clear();

            AdicionarNavegador("Microsoft Edge");
            AdicionarNavegador("Google Chrome");
            AdicionarNavegador("Mozilla Firefox");

            AtualizarAltura();
        }

        private void AdicionarNavegador(string nome)
        {
            BrowserNode browser = new BrowserNode
            {
                Name = nome
            };

            string[] categorias =
  {
    "Cache de navegação",
    "Cache de GPU",
    "Cache de código",
    "Histórico de navegação e downloads",
    "Cookies e dados de sites",
    "Sessões"
};

            foreach (string categoria in categorias)
            {
                browser.Categories.Add(new CategoryNode
                {
                    Name = categoria
                });
            }

            browsers.Add(browser);
        }

        private void AtualizarAltura()
        {
            alturaConteudo = HeaderHeight;

            foreach (BrowserNode browser in browsers)
            {
                alturaConteudo += ParentHeight;

                if (browser.Expanded)
                {
                    alturaConteudo +=
                        browser.Categories.Count * ChildHeight;
                }
            }

            AtualizarBarraVertical();

            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            AtualizarBarraVertical();

            Invalidate();
        }

        public long SelectedBytes
        {
            get
            {
                long total = 0;

                foreach (BrowserNode browser in browsers)
                {
                    foreach (CategoryNode category in browser.Categories)
                    {
                        if (category.Checked)
                            total += category.SizeBytes;
                    }
                }

                return total;
            }
        }



        private void AtualizarBarraVertical()
        {
            int larguraBarra =
                SystemInformation.VerticalScrollBarWidth;

            int alturaVisivel =
                Math.Max(1, ClientSize.Height - HeaderHeight);

            bool precisaRolar =
                alturaConteudo > ClientSize.Height;

            scrollVertical.Visible = precisaRolar;

            if (precisaRolar)
            {
                scrollVertical.SetBounds(
                    ClientSize.Width - larguraBarra,
                    0,
                    larguraBarra,
                    ClientSize.Height);

                scrollVertical.Minimum = 0;
                scrollVertical.SmallChange = ChildHeight;
                scrollVertical.LargeChange = alturaVisivel;

                scrollVertical.Maximum =
                    Math.Max(0, alturaConteudo - HeaderHeight - 1);

                int valorMaximo = Math.Max(
                    0,
                    scrollVertical.Maximum -
                    scrollVertical.LargeChange + 1);

                if (deslocamentoVertical > valorMaximo)
                    deslocamentoVertical = valorMaximo;

                scrollVertical.Value = deslocamentoVertical;
            }
            else
            {
                deslocamentoVertical = 0;

                if (scrollVertical.Value != 0)
                    scrollVertical.Value = 0;
            }
        }

        public List<BrowserCleanupSelectionItem> GetSelectedItems()
        {
            List<BrowserCleanupSelectionItem> resultado =
                new List<BrowserCleanupSelectionItem>();

            foreach (BrowserNode browser in browsers)
            {
                foreach (CategoryNode category in browser.Categories)
                {
                    if (category.Checked)
                    {
                        resultado.Add(new BrowserCleanupSelectionItem
                        {
                            BrowserName = browser.Name,
                            CategoryName = category.Name,
                            SizeBytes = category.SizeBytes
                        });
                    }
                }
            }

            return resultado;
        }

        public void SetCategorySize(
            string browserName,
            string categoryName,
            long sizeBytes)
        {
            foreach (BrowserNode browser in browsers)
            {
                if (!browser.Name.Equals(
                    browserName,
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                foreach (CategoryNode category in browser.Categories)
                {
                    if (category.Name.Equals(
                        categoryName,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        category.SizeBytes = Math.Max(0, sizeBytes);
                        category.HasSize = true;

                        Invalidate();
                        return;
                    }
                }
            }
        }

        public void ResetSelection()
        {
            foreach (BrowserNode browser in browsers)
            {
                foreach (CategoryNode category in browser.Categories)
                    category.Checked = false;
            }

            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ClearAnalysis()
        {
            foreach (BrowserNode browser in browsers)
            {
                foreach (CategoryNode category in browser.Categories)
                {
                    category.SizeBytes = 0;
                    category.HasSize = false;
                    category.Checked = false;
                }
            }

            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        private bool TodosSelecionados(BrowserNode browser)
        {
            foreach (CategoryNode category in browser.Categories)
            {
                if (!category.Checked)
                    return false;
            }

            return true;
        }

        private bool AlgunsSelecionados(BrowserNode browser)
        {
            bool algum = false;
            bool todos = true;

            foreach (CategoryNode category in browser.Categories)
            {
                if (category.Checked)
                    algum = true;
                else
                    todos = false;
            }

            return algum && !todos;
        }

        private void AlternarNavegador(BrowserNode browser)
        {
            bool marcar = !TodosSelecionados(browser);

            foreach (CategoryNode category in browser.Categories)
                category.Checked = marcar;

            SelectionChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        private void AlternarCategoria(CategoryNode category)
        {
            category.Checked = !category.Checked;

            SelectionChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        private List<VisibleRow> ObterLinhas()
        {
            List<VisibleRow> linhas = new List<VisibleRow>();

            int y = HeaderHeight;

            foreach (BrowserNode browser in browsers)
            {
                linhas.Add(new VisibleRow
                {
                    Browser = browser,
                    IsParent = true,
                    Y = y
                });

                y += ParentHeight;

                if (!browser.Expanded)
                    continue;

                foreach (CategoryNode category in browser.Categories)
                {
                    linhas.Add(new VisibleRow
                    {
                        Browser = browser,
                        Category = category,
                        IsParent = false,
                        Y = y
                    });

                    y += ChildHeight;
                }
            }

            return linhas;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;

            g.Clear(BackColor);

            int largura = LarguraVisivel;

            using (SolidBrush headerBrush =
                new SolidBrush(Color.FromArgb(240, 242, 245)))
            using (Pen linePen =
                new Pen(Color.FromArgb(215, 218, 222)))
            using (Brush textBrush =
                new SolidBrush(ForeColor))
            {
                // Cabeçalho fixo
                g.FillRectangle(
                    headerBrush,
                    0, 0, largura, HeaderHeight);

                using (Font headerFont =
                    new Font(Font, FontStyle.Bold))
                using (StringFormat format =
                    new StringFormat())
                {
                    g.DrawString(
                        "Navegador / Categoria",
                        headerFont,
                        textBrush,
                        12, 8);

                    format.Alignment = StringAlignment.Far;

                    g.DrawString(
                        "Tamanho",
                        headerFont,
                        textBrush,
                        new RectangleF(
                            largura - 110,
                            8,
                            95,
                            HeaderHeight),
                        format);
                }

                g.DrawLine(
                    linePen,
                    0,
                    HeaderHeight - 1,
                    largura,
                    HeaderHeight - 1);

                // Área rolável: somente as linhas abaixo do cabeçalho
                GraphicsState estado = g.Save();

                g.SetClip(new Rectangle(
                    0,
                    HeaderHeight,
                    largura,
                    Math.Max(0, ClientSize.Height - HeaderHeight)));

                g.TranslateTransform(
                    0,
                    -deslocamentoVertical);

                foreach (VisibleRow row in ObterLinhas())
                {
                    DesenharLinha(
                        g,
                        row,
                        linePen,
                        textBrush);
                }

                g.Restore(estado);
            }
        }

        private void DesenharLinha(
            Graphics g,
            VisibleRow row,
            Pen linePen,
            Brush textBrush)
        {
            int y = row.Y;

            if (row.IsParent)
            {
                using (Brush bg =
                    new SolidBrush(Color.FromArgb(248, 249, 251)))
                {
                    g.FillRectangle(bg, 0, y, LarguraVisivel, ParentHeight);
                }

                DesenharSeta(
                    g,
                    13,
                    y + 10,
                    row.Browser.Expanded);

                Rectangle checkRect =
                    new Rectangle(34, y + 8, 14, 14);

                bool all = TodosSelecionados(row.Browser);
                bool partial = AlgunsSelecionados(row.Browser);

                DesenharCheckbox(g, checkRect, all, partial);

                using (Font boldFont =
                    new Font(Font, FontStyle.Bold))
                {
                    g.DrawString(
                        row.Browser.Name,
                        boldFont,
                        textBrush,
                        56,
                        y + 6);
                }

                long total = 0;
                bool hasSize = false;

                foreach (CategoryNode category in row.Browser.Categories)
                {
                    total += category.SizeBytes;
                    if (category.HasSize)
                        hasSize = true;
                }

                DesenharTamanho(
                    g,
                    hasSize ? FormatarTamanho(total) : "—",
                    y,
                    ParentHeight);
            }
            else
            {
                Rectangle checkRect =
                    new Rectangle(49, y + 6, 14, 14);

                DesenharCheckbox(
                    g,
                    checkRect,
                    row.Category.Checked,
                    false);

                g.DrawString(
                    row.Category.Name,
                    Font,
                    textBrush,
                    72,
                    y + 5);

                DesenharTamanho(
                    g,
                    row.Category.HasSize
                        ? FormatarTamanho(row.Category.SizeBytes)
                        : "—",
                    y,
                    ChildHeight);
            }

            g.DrawLine(
                linePen,
                0,
                y + (row.IsParent ? ParentHeight : ChildHeight) - 1,
               LarguraVisivel,
                y + (row.IsParent ? ParentHeight : ChildHeight) - 1);
        }

        private void DesenharCheckbox(
            Graphics g,
            Rectangle rect,
            bool marcado,
            bool parcial)
        {
            ControlPaint.DrawCheckBox(
                g,
                rect,
                marcado
                    ? ButtonState.Checked
                    : ButtonState.Normal);

            if (parcial)
            {
                using (Brush brush =
                    new SolidBrush(Color.FromArgb(60, 100, 170)))
                {
                    g.FillRectangle(
                        brush,
                        rect.X + 3,
                        rect.Y + 6,
                        rect.Width - 6,
                        3);
                }
            }
        }

        private void DesenharSeta(
            Graphics g,
            int x,
            int y,
            bool expanded)
        {
            Point[] pontos;

            if (expanded)
            {
                pontos = new[]
                {
                    new Point(x, y),
                    new Point(x + 8, y),
                    new Point(x + 4, y + 5)
                };
            }
            else
            {
                pontos = new[]
                {
                    new Point(x, y),
                    new Point(x, y + 8),
                    new Point(x + 5, y + 4)
                };
            }

            using (Brush brush =
                new SolidBrush(Color.FromArgb(90, 90, 90)))
            {
                g.FillPolygon(brush, pontos);
            }
        }

        private void DesenharTamanho(
            Graphics g,
            string texto,
            int y,
            int altura)
        {
            StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Far,
                LineAlignment = StringAlignment.Center
            };

            g.DrawString(
                texto,
                Font,
                Brushes.DimGray,
                new RectangleF(
                    LarguraVisivel - 110,
                    y,
                    95,
                    altura),
                format);
        }

        public static string FormatarTamanho(long bytes)
        {
            string[] unidades =
            {
                "B", "KB", "MB", "GB", "TB"
            };

            double tamanho = Math.Max(0, bytes);
            int indice = 0;

            while (tamanho >= 1024 && indice < unidades.Length - 1)
            {
                tamanho /= 1024;
                indice++;
            }

            return tamanho.ToString("0.##") +
                   " " + unidades[indice];
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);

            // Ignora cliques na barra de rolagem
            if (scrollVertical.Visible &&
                e.X >= scrollVertical.Left)
                return;

            if (e.Y < HeaderHeight)
                return;

            int mouseY = e.Y + deslocamentoVertical;

            foreach (VisibleRow row in ObterLinhas())
            {
                int altura = row.IsParent
                    ? ParentHeight
                    : ChildHeight;

                if (mouseY < row.Y ||
                    mouseY >= row.Y + altura)
                    continue;

                if (row.IsParent)
                {
                    if (e.X >= 8 && e.X <= 29)
                    {
                        row.Browser.Expanded =
                            !row.Browser.Expanded;

                        AtualizarAltura();
                    }
                    else
                    {
                        AlternarNavegador(row.Browser);
                    }
                }
                else
                {
                    AlternarCategoria(row.Category);
                }

                return;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);

            if (!scrollVertical.Visible)
                return;

            int deslocamento = e.Delta > 0
                ? -scrollVertical.SmallChange
                : scrollVertical.SmallChange;

            int valorMaximo = Math.Max(
                0,
                scrollVertical.Maximum -
                scrollVertical.LargeChange + 1);

            int novoValor = Math.Max(
                0,
                Math.Min(
                    valorMaximo,
                    scrollVertical.Value + deslocamento));

            scrollVertical.Value = novoValor;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (scrollVertical.Visible &&
                e.X >= scrollVertical.Left)
            {
                Cursor = Cursors.Default;
                return;
            }

            Cursor = e.Y >= HeaderHeight
                ? Cursors.Hand
                : Cursors.Default;
        }
    }
}

