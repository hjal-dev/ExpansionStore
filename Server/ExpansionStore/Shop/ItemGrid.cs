using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;

namespace ExpansionStore.Server.Shop;

public class ItemGridCell
{
    [JsonPropertyName("w")]
    public int Width { get; set; } = 1;

    [JsonPropertyName("h")]
    public int Height { get; set; } = 1;

    [JsonPropertyName("color")]
    public string Color { get; set; } = "";

    [JsonPropertyName("value")]
    public string Value { get; set; } = "";

    [JsonPropertyName("valueColor")]
    public string ValueColor { get; set; } = "";

    [JsonPropertyName("image")]
    public string Image { get; set; } = "";
}

[Injectable(InjectionType.Singleton)]
public class ItemGrid(StoreCatalog catalog, ISptLogger<ItemGrid> logger)
{
    private const int CardMinColumns = 3;
    private const int CardMaxColumns = 10;
    private const double CardShape = 0.72;
    private const int PageMinColumns = 6;
    private const int PageMaxColumns = 16;
    private const double PageShape = 0.8;
    private const int PopupMinColumns = 10;
    private const int PopupMaxColumns = 24;
    private const double PopupShape = 0.42;

    private readonly object _lock = new object();
    private Dictionary<string, List<ItemGridCell>>? _grids;

    private class PlacedCell
    {
        public ItemGridCell Cell { get; set; } = new ItemGridCell();
        public int X { get; set; }
        public int Y { get; set; }
    }

    private class GridLayout
    {
        public int Columns { get; set; }
        public int Rows { get; set; }
        public int Hidden { get; set; }
        public List<PlacedCell> Placed { get; set; } = new List<PlacedCell>();
    }

    public string CardHtml(string offerId)
    {
        return Build(offerId, CardMinColumns, CardMaxColumns, CardShape, "xs-grid xs-grid--card");
    }

    public string PageHtml(string offerId)
    {
        return Build(offerId, PageMinColumns, PageMaxColumns, PageShape, "xs-grid xs-grid--page");
    }

    public string PopupHtml(string offerId)
    {
        return Build(offerId, PopupMinColumns, PopupMaxColumns, PopupShape, "xs-grid xs-grid--popup");
    }

    private string Build(string offerId, int minColumns, int maxColumns, double shape, string cssClass)
    {
        if (!Load().TryGetValue(offerId, out List<ItemGridCell>? cells) || cells.Count == 0)
        {
            return "";
        }

        List<ItemGridCell> biggestFirst = new List<ItemGridCell>(cells);
        biggestFirst.Sort(
            delegate(ItemGridCell a, ItemGridCell b)
            {
                return (b.Width * b.Height).CompareTo(a.Width * a.Height);
            }
        );

        GridLayout layout = Arrange(cells, minColumns, shape);
        for (int columns = minColumns; columns <= maxColumns && layout.Hidden > 0; columns++)
        {
            GridLayout byValue = Arrange(cells, columns, shape);
            GridLayout bySize = Arrange(biggestFirst, columns, shape);
            GridLayout best = bySize.Hidden < byValue.Hidden ? bySize : byValue;
            if (best.Hidden <= layout.Hidden)
            {
                layout = best;
            }
        }

        return Draw(layout, cssClass);
    }

    private static GridLayout Arrange(List<ItemGridCell> cells, int columns, double shape)
    {
        GridLayout layout = new GridLayout();
        layout.Columns = columns;
        layout.Rows = Math.Max(1, (int)Math.Floor(columns * shape));
        bool[,] used = new bool[columns, layout.Rows];

        foreach (ItemGridCell cell in cells)
        {
            if (!Place(layout, used, cell))
            {
                layout.Hidden++;
            }
        }

        return layout;
    }

    private static bool Place(GridLayout layout, bool[,] used, ItemGridCell cell)
    {
        for (int y = 0; y + cell.Height <= layout.Rows; y++)
        {
            for (int x = 0; x + cell.Width <= layout.Columns; x++)
            {
                if (!IsFree(used, cell, x, y))
                {
                    continue;
                }

                for (int column = x; column < x + cell.Width; column++)
                {
                    for (int row = y; row < y + cell.Height; row++)
                    {
                        used[column, row] = true;
                    }
                }

                PlacedCell placed = new PlacedCell();
                placed.Cell = cell;
                placed.X = x;
                placed.Y = y;
                layout.Placed.Add(placed);
                return true;
            }
        }

        return false;
    }

    private static bool IsFree(bool[,] used, ItemGridCell cell, int x, int y)
    {
        for (int column = x; column < x + cell.Width; column++)
        {
            for (int row = y; row < y + cell.Height; row++)
            {
                if (used[column, row])
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static string Draw(GridLayout layout, string cssClass)
    {
        StringBuilder html = new StringBuilder();
        html.Append("<div class=\"").Append(cssClass);
        html.Append("\"><div class=\"xs-grid__area\" style=\"padding-bottom:").Append(Percent(layout.Rows, layout.Columns));
        html.Append(";background-size:").Append(Percent(1, layout.Columns)).Append(' ').Append(Percent(1, layout.Rows)).Append("\">");

        foreach (PlacedCell placed in layout.Placed)
        {
            ItemGridCell cell = placed.Cell;
            html.Append("<div class=\"xs-grid__cell\" style=\"left:").Append(Percent(placed.X, layout.Columns));
            html.Append(";top:").Append(Percent(placed.Y, layout.Rows));
            html.Append(";width:").Append(Percent(cell.Width, layout.Columns));
            html.Append(";height:").Append(Percent(cell.Height, layout.Rows)).Append("\">");
            html.Append("<div class=\"xs-grid__tint\" style=\"background-color:").Append(Encode(cell.Color)).Append("\"></div>");
            html.Append("<img class=\"xs-grid__icon\" src=\"/files/shop/").Append(Encode(cell.Image));
            html.Append(".webp\" alt=\"\" draggable=\"false\">");
            if (cell.Value.Length > 0)
            {
                html.Append("<span class=\"xs-grid__value\" style=\"color:").Append(Encode(cell.ValueColor)).Append("\">");
                html.Append(Encode(cell.Value)).Append("</span>");
            }
            html.Append("</div>");
        }

        html.Append("</div>");
        if (layout.Hidden > 0)
        {
            html.Append("<div class=\"xs-grid__more\">+").Append(layout.Hidden).Append(" more</div>");
        }

        return html.Append("</div>").ToString();
    }

    private static string Percent(int part, int whole)
    {
        return (part * 100.0 / whole).ToString("0.####", CultureInfo.InvariantCulture) + "%";
    }

    private static string Encode(string text)
    {
        return WebUtility.HtmlEncode(text);
    }

    private Dictionary<string, List<ItemGridCell>> Load()
    {
        lock (_lock)
        {
            if (_grids != null)
            {
                return _grids;
            }

            _grids = new Dictionary<string, List<ItemGridCell>>();
            foreach (ExtensionContent extension in catalog.GetExtensions())
            {
                if (string.IsNullOrEmpty(extension.Folder))
                {
                    continue;
                }

                string file = Path.Combine(extension.Folder, "grid.json");
                if (File.Exists(file))
                {
                    ReadFile(file, _grids);
                }
            }

            return _grids;
        }
    }

    private void ReadFile(string file, Dictionary<string, List<ItemGridCell>> grids)
    {
        try
        {
            Dictionary<string, List<ItemGridCell>>? found = JsonSerializer.Deserialize<Dictionary<string, List<ItemGridCell>>>(
                File.ReadAllText(file)
            );
            if (found == null)
            {
                return;
            }

            foreach (KeyValuePair<string, List<ItemGridCell>> entry in found)
            {
                grids[entry.Key] = entry.Value;
            }
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] couldn't read " + file + ", its cards keep their pictures: " + error.Message);
        }
    }
}
