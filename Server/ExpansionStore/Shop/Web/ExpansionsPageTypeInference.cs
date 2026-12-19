#nullable enable annotations
#nullable disable warnings
#pragma warning disable ASP0006

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ExpansionStore.Server.Shop.Web.Generated;

internal static class TypeInference
{
    public static void CreateCascadingValue_0<TValue>(
        RenderTreeBuilder __builder,
        int seq,
        int __seq0,
        string __arg0,
        int __seq1,
        TValue __arg1,
        int __seq2,
        RenderFragment __arg2
    )
    {
        __builder.OpenComponent<CascadingValue<TValue>>(seq);
        __builder.AddComponentParameter(__seq0, "Name", __arg0);
        __builder.AddComponentParameter(__seq1, "Value", __arg1);
        __builder.AddComponentParameter(__seq2, "ChildContent", __arg2);
        __builder.CloseComponent();
    }
}
