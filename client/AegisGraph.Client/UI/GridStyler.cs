using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace AegisGraph.Client.UI;

/// <summary>GridView'lara koyu, sade ve modern görünüm uygular; çip / risk çubuğu hücre çizimleri ekler.</summary>
public static class GridStyler
{
    /// <summary>Temel görünüm: çerçevesiz, yatay çizgili, büyük satırlar, küçük harfli başlıklar.</summary>
    public static void Apply(GridControl grid, GridView view, bool filterRow = false)
    {
        grid.LookAndFeel.UseDefaultLookAndFeel = true;
        view.BorderStyle = BorderStyles.NoBorder;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
        view.OptionsView.ShowHorizontalLines = DevExpress.Utils.DefaultBoolean.True;
        view.OptionsView.ShowAutoFilterRow = filterRow;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.OptionsSelection.EnableAppearanceHideSelection = false;
        view.OptionsCustomization.AllowColumnMoving = false;
        view.OptionsCustomization.AllowQuickHideColumns = false;
        view.OptionsMenu.EnableColumnMenu = false;
        var dpi = Theme.Scale(grid);
        view.RowHeight = (int)(46 * dpi);
        view.ColumnPanelRowHeight = (int)(38 * dpi);

        var font = Theme.Font(9.5f);
        view.Appearance.Empty.BackColor = Theme.Surface;
        view.Appearance.Row.BackColor = Theme.Surface;
        view.Appearance.Row.ForeColor = Theme.Text;
        view.Appearance.Row.Font = (Font)font.Clone();
        view.Appearance.Row.Options.UseBackColor = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.Appearance.Row.Options.UseFont = true;
        view.Appearance.Row.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        view.Appearance.FocusedRow.BackColor = Theme.Surface2;
        view.Appearance.FocusedRow.ForeColor = Theme.Text;
        view.Appearance.SelectedRow.BackColor = Theme.Surface2;
        view.Appearance.SelectedRow.ForeColor = Theme.Text;
        view.Appearance.HideSelectionRow.BackColor = Theme.Surface2;
        view.Appearance.HideSelectionRow.ForeColor = Theme.Text;
        view.Appearance.HorzLine.BackColor = Theme.Border;
        view.Appearance.HeaderPanel.BackColor = Theme.Surface;
        view.Appearance.HeaderPanel.ForeColor = Theme.Muted;
        view.Appearance.HeaderPanel.Font = (Font)Theme.Semibold(8.5f).Clone();
        view.Appearance.HeaderPanel.Options.UseBackColor = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.HeaderPanel.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        view.Appearance.HeaderPanel.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        view.Appearance.FilterPanel.BackColor = Theme.Surface;
        view.Appearance.FilterPanel.ForeColor = Theme.Muted;
    }

    /// <summary>Kolon başlığını büyük harfli yapar, hücre içeriğine sol boşluk verir.</summary>
    public static void Prepare(GridView view)
    {
        foreach (GridColumn c in view.Columns)
        {
            c.Caption = c.GetCaption().ToUpper(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
            c.AppearanceCell.Options.UseTextOptions = true;
            c.AppearanceHeader.Options.UseTextOptions = true;
            c.AppearanceCell.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;
            c.AppearanceCell.TextOptions.WordWrap = DevExpress.Utils.WordWrap.NoWrap;
            c.AppearanceCell.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            c.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
            c.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
            c.MinWidth = 40;
        }
    }

    /// <summary>Kolon başlığı ve hücre içi metin için yatay hizalama (ör. sayılar sağa).</summary>
    public static void Align(GridColumn c, DevExpress.Utils.HorzAlignment h)
    {
        c.AppearanceCell.Options.UseTextOptions = true;
        c.AppearanceHeader.Options.UseTextOptions = true;
        c.AppearanceCell.TextOptions.HAlignment = h;
        c.AppearanceHeader.TextOptions.HAlignment = h;
    }

    /// <summary>Metin hücresine sol iç boşluk için çip/çubuk ile aynı hizayı verir; renkli çip çizer.</summary>
    public static void ChipColumn(GridView view, string field, Func<string, Color> colorOf, float scale)
    {
        view.CustomDrawCell += (_, e) =>
        {
            if (e.Column.FieldName != field) return;
            e.Appearance.FillRectangle(e.Cache, e.Bounds);
            var text = e.CellValue as string ?? "";
            if (text.Length > 0) Painter.Chip(e.Graphics, e.Bounds, text, colorOf(text), scale);
            e.Handled = true;
        };
    }

    /// <summary>0..1 aralığındaki sayısal hücreyi risk çubuğu olarak çizer.</summary>
    public static void BarColumn(GridView view, string field, float scale, Func<double, double>? normalize = null, string format = "0.00")
    {
        view.CustomDrawCell += (_, e) =>
        {
            if (e.Column.FieldName != field) return;
            e.Appearance.FillRectangle(e.Cache, e.Bounds);
            if (e.CellValue is not IConvertible v) { e.Handled = true; return; }
            var d = Convert.ToDouble(v);
            var n = normalize?.Invoke(d) ?? d;
            Painter.RiskBar(e.Graphics, e.Bounds, n, d.ToString(format), scale);
            e.Handled = true;
        };
    }

    /// <summary>Hücre içeriğine 10 px sol boşluk uygulamak için boş (DefaultDraw) yerine metni elle çizer.</summary>
    public static void PadText(GridView view, float scale, params string[] fields)
    {
        var set = new HashSet<string>(fields);
        view.CustomDrawCell += (_, e) =>
        {
            if (!set.Contains(e.Column.FieldName)) return;
            e.Appearance.FillRectangle(e.Cache, e.Bounds);
            var text = e.DisplayText ?? "";
            var rect = new RectangleF(e.Bounds.X + 10 * scale, e.Bounds.Y, e.Bounds.Width - 18 * scale, e.Bounds.Height);
            var align = e.Column.AppearanceCell.TextOptions.HAlignment == DevExpress.Utils.HorzAlignment.Far ? StringAlignment.Far : StringAlignment.Near;
            Painter.Text(e.Graphics, text, e.Appearance.Font, e.Appearance.ForeColor, rect, align);
            e.Handled = true;
        };
    }
}
