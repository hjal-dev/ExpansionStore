using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web.Components;

public class ShopMosaic : ComponentBase
{
    [Parameter]
    [EditorRequired]
    public required List<ShopBlock> Blocks { get; set; }

    [Parameter]
    [EditorRequired]
    public required Dictionary<string, ShopPrice> Prices { get; set; }

    [Parameter]
    public string? Token { get; set; }

    [Parameter]
    public int Balance { get; set; }

    [Parameter]
    public HashSet<string>? PurchasedOffers { get; set; }

    [Parameter]
    public EventCallback<string> OnBuy { get; set; }

    private int Rows
    {
        get
        {
            if (Blocks.Count != 0)
            {
                return Blocks.Max((ShopBlock block) => block.Position.Y + Size(block).Height);
            }
            return 0;
        }
    }

    [Inject]
    private IJSRuntime JS { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await JS.InvokeVoidAsync("shopLayoutMosaic");
    }

    private static string ItemStyle(ShopBlock block)
    {
        var (value, value2) = Size(block);
        return $"top: calc({block.Position.Y} * var(--grid-cell-height)); left: calc({block.Position.X} * var(--grid-column-width)); width: calc({value} * var(--grid-column-width)); height: calc({value2} * var(--grid-cell-height));";
    }

    private static string ContentClass(ShopBlock block)
    {
        if (!block.Tags.Contains("FREE"))
        {
            return "grid-stack-item-content--default";
        }
        return "grid-stack-item-content--free";
    }

    private static (int Width, int Height) Size(ShopBlock block)
    {
        string[] array = (block.AspectRatio ?? "1:1").Split(':');
        int result;
        int item = ((array.Length != 2 || !int.TryParse(array[1], out result)) ? 1 : Math.Max(1, result));
        int result2;
        int item2 = ((array.Length != 2 || !int.TryParse(array[0], out result2)) ? 1 : Math.Max(1, result2));
        return (Width: item, Height: item2);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "section");
        builder.AddAttribute(1, "class", "p-2 h-full");
        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "class", "grid-stack grid-stack--pending");
        builder.AddAttribute(4, "data-rows", Rows);
        builder.AddAttribute(
            5,
            "style",
            "--grid-column-width: 25%; --grid-margin-top: 10px; --grid-margin-right: 10px; --grid-margin-bottom: 10px; --grid-margin-left: 10px;"
        );
        foreach (ShopBlock block in Blocks)
        {
            ShopPrice valueOrDefault = Prices.GetValueOrDefault(block.OfferId.ToString());
            builder.OpenElement(6, "div");
            builder.AddAttribute(7, "class", "grid-stack-item");
            builder.AddAttribute(8, "style", ItemStyle(block));
            builder.OpenElement(9, "div");
            builder.AddAttribute(10, "class", "grid-stack-item-content " + ContentClass(block));
            builder.OpenElement(11, "div");
            builder.AddAttribute(12, "class", "grid-stack-item-content__inner");
            builder.OpenComponent<ProductCard>(13);
            builder.AddComponentParameter(14, "Block", RuntimeHelpers.TypeCheck(block));
            builder.AddComponentParameter(15, "Price", RuntimeHelpers.TypeCheck(valueOrDefault));
            builder.AddComponentParameter(16, "Token", RuntimeHelpers.TypeCheck(Token));
            builder.AddComponentParameter(
                17,
                "CanBuy",
                RuntimeHelpers.TypeCheck((object)valueOrDefault != null && Balance >= valueOrDefault.AmountWithDiscount)
            );
            builder.AddComponentParameter(
                18,
                "Purchased",
                RuntimeHelpers.TypeCheck(!block.Countable && (PurchasedOffers?.Contains(block.OfferId.ToString()) ?? false))
            );
            builder.AddComponentParameter(19, "OnBuy", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnBuy)));
            builder.CloseComponent();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();
    }
}
