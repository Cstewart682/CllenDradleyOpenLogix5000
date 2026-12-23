using System.Drawing.Printing;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Printing for routine documents (the Studio 5000 File ▸ Print equivalent): ladder routines are
/// rendered through the graphical canvas — content scaled to fit the page width, paginated
/// top-to-bottom, with a title header and page number on every page — and structured-text sources
/// print as paginated monospaced lines.
/// </summary>
public static class LadderPrinter
{
    /// <summary>Prints a ladder routine. Returns true when the print job was submitted.</summary>
    public static bool PrintLadder(Form owner, LadderContent? content, string title, string subtitle)
    {
        if (content == null || !HasExtent(content)) return false;
        return Submit(owner, BuildLadderDocument(content, title, subtitle));
    }

    /// <summary>Shows the paginated print preview (Studio 5000's Print dialog equivalent) for a
    /// ladder routine; the preview toolbar's print button submits the job.</summary>
    public static void PrintPreviewLadder(Form owner, LadderContent? content, string title, string subtitle)
    {
        if (content == null || !HasExtent(content)) return;
        ShowPreview(owner, BuildLadderDocument(content, title, subtitle), title);
    }

    private static bool HasExtent(LadderContent content)
    {
        var size = LadderCanvasControl.MeasureContent(content);
        return size.Width > 0 && size.Height > 0;
    }

    private static PrintDocument BuildLadderDocument(LadderContent content, string title, string subtitle)
    {
        var size = LadderCanvasControl.MeasureContent(content);
        // The canvas is never added to a UI and owns no handle; the document closure keeps it
        // alive for the life of the print/preview job.
        var canvas = new LadderCanvasControl { Content = content };
        var doc = new PrintDocument { DocumentName = title };
        float yCursor = 0;
        int pageNum = 0;
        doc.PrintPage += (_, e) =>
        {
            pageNum++;
            var g = e.Graphics!;
            var area = g.VisibleClipBounds;

            using var titleFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            using var subFont = new Font("Segoe UI", 8F);
            g.DrawString(title, titleFont, Brushes.Black, area.X, area.Y);
            g.DrawString($"{subtitle}    {DateTime.Now:yyyy-MM-dd HH:mm}", subFont, Brushes.DimGray,
                area.X, area.Y + titleFont.GetHeight(g) + 2);
            g.DrawString($"Page {pageNum}", subFont, Brushes.DimGray,
                area.Right - 60, area.Bottom - subFont.GetHeight(g) - 4);

            float headerH = titleFont.GetHeight(g) + subFont.GetHeight(g) + 8;
            float footerH = subFont.GetHeight(g) + 4;
            float contentTop = area.Y + headerH;
            float contentH = area.Height - headerH - footerH;
            if (contentH <= 0) { e.HasMorePages = false; return; }

            // Fit the content width to the page (never enlarge past 100%), then paginate vertically.
            float scale = Math.Min(1.0f, (float)(area.Width / size.Width));
            float unitsPerPage = contentH / scale;

            var state = g.Save();
            g.TranslateTransform(area.X, contentTop);
            g.ScaleTransform(scale, scale);
            g.TranslateTransform(0, -yCursor);
            canvas.PaintForPrint(g);
            g.Restore(state);

            yCursor += unitsPerPage;
            e.HasMorePages = yCursor < size.Height;
        };

        return doc;
    }

    /// <summary>Prints a structured-text source as paginated monospaced lines.</summary>
    public static bool PrintText(Form owner, string title, string text)
        => Submit(owner, BuildTextDocument(title, text));

    /// <summary>Shows the print preview for a paginated text document (ST sources, tables, …).</summary>
    public static void PrintPreviewText(Form owner, string title, string text)
        => ShowPreview(owner, BuildTextDocument(title, text), title);

    private static PrintDocument BuildTextDocument(string title, string text)
    {
        var doc = new PrintDocument { DocumentName = title };
        var lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        int lineIndex = 0;
        int pageNum = 0;
        doc.PrintPage += (_, e) =>
        {
            pageNum++;
            var g = e.Graphics!;
            var area = g.VisibleClipBounds;

            using var titleFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            using var subFont = new Font("Segoe UI", 8F);
            using var mono = new Font("Consolas", 10F);
            g.DrawString(title, titleFont, Brushes.Black, area.X, area.Y);
            g.DrawString($"{DateTime.Now:yyyy-MM-dd HH:mm}", subFont, Brushes.DimGray,
                area.X, area.Y + titleFont.GetHeight(g) + 2);
            g.DrawString($"Page {pageNum}", subFont, Brushes.DimGray,
                area.Right - 60, area.Bottom - subFont.GetHeight(g) - 4);

            float top = area.Y + titleFont.GetHeight(g) + subFont.GetHeight(g) + 10;
            float lineHeight = mono.GetHeight(g);
            float bottom = area.Bottom - subFont.GetHeight(g) - 8;
            float maxLines = Math.Max(1, (bottom - top) / lineHeight);

            float y = top;
            int drawn = 0;
            while (lineIndex < lines.Length && drawn < maxLines)
            {
                g.DrawString(lines[lineIndex], mono, Brushes.Black, area.X + 4, y);
                lineIndex++;
                y += lineHeight;
                drawn++;
            }
            e.HasMorePages = lineIndex < lines.Length;
        };

        return doc;
    }

    /// <summary>Prints a formatted text table (tag lists, cross references, …) as monospaced
    /// columns scaled to fit the page width.</summary>
    public static bool PrintTextTable(Form owner, string title, IReadOnlyList<string> headers, IEnumerable<string[]> rows)
        => PrintText(owner, title, BuildTableText(headers, rows));

    /// <summary>Formats a table as monospaced, page-width-scaled columns (used by print and preview).</summary>
    public static string BuildTableText(IReadOnlyList<string> headers, IEnumerable<string[]> rows)
    {
        var body = rows.ToList();
        var widths = headers.Select(h => h.Length).ToList();
        foreach (var r in body)
            for (int i = 0; i < Math.Min(widths.Count, r.Length); i++)
                widths[i] = Math.Max(widths[i], r[i]?.Length ?? 0);

        // Consolas fits ~85 characters across a letter page; scale columns down when needed.
        const int pageChars = 84;
        int total = widths.Sum() + 2 * widths.Count;
        if (total > pageChars)
        {
            double f = (double)pageChars / total;
            for (int i = 0; i < widths.Count; i++) widths[i] = Math.Max(4, (int)(widths[i] * f));
        }

        string PadRow(string[] cells)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < widths.Count; i++)
            {
                string v = i < cells.Length ? (cells[i] ?? "") : "";
                if (v.Length > widths[i]) v = v[..widths[i]];
                sb.Append(v.PadRight(widths[i]));
                if (i < widths.Count - 1) sb.Append("  ");
            }
            return sb.ToString();
        }

        var sb2 = new System.Text.StringBuilder();
        sb2.AppendLine(PadRow(headers.ToArray()));
        sb2.AppendLine(new string('-', Math.Min(pageChars, widths.Sum() + 2 * widths.Count)));
        foreach (var r in body) sb2.AppendLine(PadRow(r));
        return sb2.ToString();
    }

    private static void ShowPreview(Form owner, PrintDocument doc, string title)
    {
        try
        {
            using var prev = new PrintPreviewDialog
            {
                Document = doc,
                WindowState = FormWindowState.Maximized,
                Text = $"Print Preview — {title}",
                UseAntiAlias = true,
            };
            prev.ShowDialog(owner);
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, $"Print preview failed:\n{ex.Message}", "Print error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            doc.Dispose();
        }
    }

    private static bool Submit(Form owner, PrintDocument doc)
    {
        try
        {
            doc.Print();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, $"Print failed:\n{ex.Message}", "Print error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }
}