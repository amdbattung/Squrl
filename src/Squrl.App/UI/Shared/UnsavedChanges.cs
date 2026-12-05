using Microsoft.JSInterop;

namespace Squrl.App.UI.Shared;

public sealed class UnsavedChanges(IJSRuntime js)
{
    public ValueTask SetDirtyAsync(bool isDirty)
    {
        return js.InvokeVoidAsync(
            "squrlUnsavedChanges.setDirty",
            isDirty);
    }

    public ValueTask<bool> IsDirtyAsync()
    {
        return js.InvokeAsync<bool>(
            "squrlUnsavedChanges.isDirty");
    }

    public ValueTask<bool> ConfirmNavigationAsync()
    {
        return js.InvokeAsync<bool>(
            "squrlUnsavedChanges.confirmNavigation");
    }
}