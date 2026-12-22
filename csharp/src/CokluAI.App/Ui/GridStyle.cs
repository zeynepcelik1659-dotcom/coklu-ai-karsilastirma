namespace CokluAI.App.Ui;

/// <summary>
/// Koyu temali tablolarin (DataGridView) ekran olcegine bagli ayarlari.
/// Renkler, yazi tipleri ve sutunlar tasarimci dosyalarindadir; burada yalnizca
/// %100 disindaki ekran olceklerinde baslik yuksekligi ve hucre bosluklari buyutulur.
/// </summary>
internal static class GridStyle
{
    public static void ApplyScale(DataGridView grid)
    {
        grid.ColumnHeadersHeight = Theme.S(40);
        // Not: stilde bos birakilan alan varsa DataGridView bu ozelliklerden stilin bir KOPYASINI dondurur;
        // kopyayi degistirmek ise yaramaz. Bu yuzden kopya alinip duzeltilir ve geri atanir.
        var header = grid.ColumnHeadersDefaultCellStyle.Clone();
        header.Padding = new Padding(Theme.S(8), 0, Theme.S(8), 0);
        grid.ColumnHeadersDefaultCellStyle = header;
        var cells = grid.DefaultCellStyle.Clone();
        cells.Padding = new Padding(Theme.S(8));
        grid.DefaultCellStyle = cells;
        Theme.DarkScrollbars(grid);
        foreach (var bar in grid.Controls.OfType<ScrollBar>()) Theme.DarkScrollbars(bar); // tablonun kendi kaydirma cubuklari
    }
}
