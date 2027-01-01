using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web.Components;

public partial class ProductGallery
{
    private readonly Dictionary<int, int> _nextClip = new Dictionary<int, int>();

    private int _shown;
    private int _selected = -1;
    private int _previewing = -1;
    private int _previewCount;
    private bool _visible;
    private bool _noise;
    private bool _switching;
    private TaskCompletionSource? _settled;

    [Parameter]
    [EditorRequired]
    public required List<ShopDemonstrationItem> Images { get; set; }

    protected override void OnInitialized()
    {
        if (Images.Count > 0 && IsImage(Images[0]))
        {
            _selected = 0;
        }
    }

    private static bool IsImage(ShopDemonstrationItem item)
    {
        return item.Type == "Image";
    }

    private static bool IsSound(ShopDemonstrationItem item)
    {
        return item.Type == "Sound";
    }

    private static string FactionOf(ShopDemonstrationItem item)
    {
        return item.Faction ?? item.Sound?.Split('_')[0] ?? "";
    }

    private async Task OnThumbClick(int index)
    {
        ShopDemonstrationItem item = Images[index];
        if (IsImage(item))
        {
            await SwitchTo(index);
        }
        else if (IsSound(item))
        {
            await PlayVoice(index, item);
        }
    }

    private async Task PlayVoice(int index, ShopDemonstrationItem item)
    {
        string? clip = item.VoiceId;
        if (item.Clips.Count > 0)
        {
            _nextClip.TryGetValue(index, out int next);
            clip = item.Clips[next % item.Clips.Count];
            _nextClip[index] = (next + 1) % item.Clips.Count;
        }

        if (string.IsNullOrEmpty(clip))
        {
            return;
        }

        _previewing = index;
        _previewCount++;
        int preview = _previewCount;
        await JS.InvokeVoidAsync("shopPlaySoundPreview", clip);
        StateHasChanged();
        await Task.Delay(2000);
        if (preview == _previewCount)
        {
            _previewing = -1;
            StateHasChanged();
        }
    }

    private void OnImageSettled()
    {
        if (_settled != null)
        {
            _settled.TrySetResult();
        }
        else if (!_switching)
        {
            _visible = true;
        }
    }

    private async Task SwitchTo(int index)
    {
        if (index == _selected || _switching)
        {
            return;
        }

        _switching = true;
        _noise = true;
        _visible = false;
        _ = JS.InvokeVoidAsync("shopSound", "OfferViewSwitchClick");
        _ = JS.InvokeVoidAsync("shopSound", "OfferViewSwitchAnimationStart");
        StateHasChanged();
        await Task.Delay(300);

        _settled = new TaskCompletionSource();
        _shown = index;
        _selected = index;
        StateHasChanged();
        await Task.WhenAny(_settled.Task, Task.Delay(5000));

        _settled = null;
        _noise = false;
        StateHasChanged();
        await Task.Delay(32);

        _visible = true;
        StateHasChanged();
        await Task.Delay(300);
        _switching = false;
    }
}
