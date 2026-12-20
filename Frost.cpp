#include <windows.h>
#include <dwmapi.h>
#include <DispatcherQueue.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.System.h>
#include <winrt/Windows.UI.Composition.h>
#include <winrt/Windows.UI.Composition.Desktop.h>
#include <windows.ui.composition.interop.h>
#include <array>
using namespace winrt;
using namespace winrt::Windows::UI::Composition;
namespace desktop = ABI::Windows::UI::Composition::Desktop;
struct Frost
{
    Windows::System::DispatcherQueueController queue{nullptr};
    Compositor compositor{nullptr};
    std::array<Desktop::DesktopWindowTarget, 3> targets{nullptr, nullptr, nullptr};
    Frost()
    {
        if (!Windows::System::DispatcherQueue::GetForCurrentThread())
        {
            DispatcherQueueOptions options{sizeof(options), DQTYPE_THREAD_CURRENT, DQTAT_COM_STA};
            check_hresult(CreateDispatcherQueueController(
                options, reinterpret_cast<ABI::Windows::System::IDispatcherQueueController **>(put_abi(queue))));
        }
        compositor = Compositor();
    }
    void apply(HWND hwnd, int index, float w, float h)
    {
        auto &target = targets.at(index);
        if (!target)
        {
            BOOL enabled = TRUE;
            check_hresult(DwmSetWindowAttribute(hwnd, DWMWA_USE_HOSTBACKDROPBRUSH, &enabled, sizeof enabled));
            auto bridge = compositor.as<desktop::ICompositorDesktopInterop>();
            check_hresult(bridge->CreateDesktopWindowTarget(
                hwnd, false, reinterpret_cast<desktop::IDesktopWindowTarget **>(put_abi(target))));
        }
        auto visual = compositor.CreateSpriteVisual();
        visual.Size({w, h});
        auto mask = compositor.CreateRoundedRectangleGeometry();
        mask.Offset({.75f, .75f});
        mask.Size({w - 1.5f, h - 1.5f});
        mask.CornerRadius({h * .5f - .75f, h * .5f - .75f});
        visual.Clip(compositor.CreateGeometricClip(mask));
        visual.Brush(compositor.CreateHostBackdropBrush());
        target.Root(visual);
    }
};
static Frost *state;
extern "C" __declspec(dllexport) HRESULT ClipBlur(HWND hwnd, int index, int w, int h) noexcept
{
    try
    {
        if (!state)
            state = new Frost();
        state->apply(hwnd, index, float(w), float(h));
        return S_OK;
    }
    catch (...)
    {
        return to_hresult();
    }
}
extern "C" __declspec(dllexport) void CloseBlur() noexcept
{
    delete state;
    state = nullptr;
}
