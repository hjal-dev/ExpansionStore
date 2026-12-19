using System.Text.Json.Serialization;

namespace ExpansionStore.Server.Shop;

public sealed record ShopPlacement
{
    public const string Top = "top";
    public const string Bottom = "bottom";

    [JsonPropertyName("tabId")]
    public string TabId { get; set; } = "";

    [JsonPropertyName("position")]
    public string Position { get; set; } = Bottom;

    [JsonPropertyName("blocks")]
    public List<ShopBlock> Blocks { get; set; } = new List<ShopBlock>();
}

public static class PageLayout
{
    public const int Columns = 4;

    public static (int Width, int Height) Size(string? aspectRatio)
    {
        int height = 1;
        int width = 1;
        string[] parts = (aspectRatio ?? "1:1").Split(':');
        if (parts.Length == 2)
        {
            int.TryParse(parts[0], out height);
            int.TryParse(parts[1], out width);
        }

        return (Math.Max(1, width), Math.Max(1, height));
    }

    public static bool Fits(HashSet<string> taken, int x, int y, int columns, int rows)
    {
        for (int dy = 0; dy < rows; dy++)
        {
            for (int dx = 0; dx < columns; dx++)
            {
                if (taken.Contains((x + dx) + "," + (y + dy)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static void Take(HashSet<string> taken, int x, int y, int columns, int rows)
    {
        for (int dy = 0; dy < rows; dy++)
        {
            for (int dx = 0; dx < columns; dx++)
            {
                taken.Add((x + dx) + "," + (y + dy));
            }
        }
    }

    private static List<ShopBlock> InReadingOrder(List<ShopBlock> blocks)
    {
        List<ShopBlock> ordered = new List<ShopBlock>(blocks);
        ordered.Sort(
            delegate(ShopBlock a, ShopBlock b)
            {
                int byRow = a.Position.Y.CompareTo(b.Position.Y);
                return byRow != 0 ? byRow : a.Position.X.CompareTo(b.Position.X);
            }
        );
        return ordered;
    }

    public static List<ShopBlock> Flow(List<ShopBlock> blocks)
    {
        HashSet<string> taken = new HashSet<string>();
        List<ShopBlock> placed = new List<ShopBlock>();
        foreach (ShopBlock block in blocks)
        {
            (int width, int height) = Size(block.AspectRatio);
            int columns = Math.Min(width, Columns);
            int x = 0;
            int y = 0;
            while (!Fits(taken, x, y, columns, height))
            {
                x++;
                if (x + columns > Columns)
                {
                    x = 0;
                    y++;
                }
            }

            Take(taken, x, y, columns, height);
            placed.Add(
                block with
                {
                    Position = new ShopGridPosition { X = x, Y = y },
                }
            );
        }

        return placed;
    }

    public static List<ShopBlock> CloseGaps(List<ShopBlock> blocks)
    {
        HashSet<string> taken = new HashSet<string>();
        List<ShopBlock> placed = new List<ShopBlock>();
        foreach (ShopBlock block in InReadingOrder(blocks))
        {
            (int columns, int rows) = Size(block.AspectRatio);
            int x = block.Position.X;
            int y = 0;
            while (!Fits(taken, x, y, columns, rows))
            {
                y++;
            }

            Take(taken, x, y, columns, rows);
            placed.Add(block with { Position = block.Position with { Y = y } });
        }

        return placed;
    }

    public static int Rows(List<ShopBlock> blocks)
    {
        int rows = 0;
        foreach (ShopBlock block in blocks)
        {
            rows = Math.Max(rows, block.Position.Y + Size(block.AspectRatio).Height);
        }

        return rows;
    }

    private static List<ShopBlock> MakeSafe(List<ShopBlock> blocks)
    {
        HashSet<string> taken = new HashSet<string>();
        List<ShopBlock> safe = new List<ShopBlock>();
        foreach (ShopBlock block in InReadingOrder(blocks))
        {
            (int columns, int rows) = Size(block.AspectRatio);
            if (columns > Columns || rows > Columns)
            {
                continue;
            }

            int x = Math.Clamp(block.Position.X, 0, Columns - columns);
            int y = Math.Clamp(block.Position.Y, 0, 200);
            while (!Fits(taken, x, y, columns, rows))
            {
                y++;
            }

            Take(taken, x, y, columns, rows);
            safe.Add(
                block with
                {
                    Position = new ShopGridPosition { X = x, Y = y },
                }
            );
        }

        return safe;
    }

    private static List<ShopBlock> MoveDown(List<ShopBlock> blocks, int rows)
    {
        List<ShopBlock> moved = new List<ShopBlock>();
        foreach (ShopBlock block in blocks)
        {
            moved.Add(block with { Position = block.Position with { Y = block.Position.Y + rows } });
        }

        return moved;
    }

    public static List<ShopBlock> Combine(List<ShopBlock> storeBlocks, List<ShopPlacement> placements)
    {
        List<ShopBlock> combined = new List<ShopBlock>();
        foreach (ShopPlacement placement in placements)
        {
            if (placement.Position == ShopPlacement.Top)
            {
                combined.AddRange(MoveDown(MakeSafe(placement.Blocks), Rows(combined)));
            }
        }

        combined.AddRange(MoveDown(storeBlocks, Rows(combined)));

        foreach (ShopPlacement placement in placements)
        {
            if (placement.Position != ShopPlacement.Top)
            {
                combined.AddRange(MoveDown(MakeSafe(placement.Blocks), Rows(combined)));
            }
        }

        return combined;
    }
}
