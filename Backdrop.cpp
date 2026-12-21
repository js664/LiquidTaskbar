// Windows XAML Diagnostics visual-tree extension. Limit changes to the taskbar frame.
// Protect thumbnail titles with a separate background. Keep the system brushes for Normal and shutdown.
#include <shobjidl.h>
#include <windows.h>
#include <xamlom.h>
#undef GetCurrentTime
#include <atomic>
#include <memory>
#include <string_view>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.UI.Xaml.Media.h>
#include <winrt/Windows.UI.Xaml.Shapes.h>
#include <winrt/Windows.UI.Xaml.h>
using namespace winrt;
namespace X = winrt::Windows::UI::Xaml;
namespace M = X::Media;
using Shape = X::Shapes::Shape;
constexpr GUID extension = {0x11af22ae, 0xe852, 0x405e, {0x98, 0xcd, 0xe6, 0x73, 0x8c, 0x5c, 0x99, 0x3f}};
constexpr auto control = L"LiquidTaskbar.Control.05";
constexpr auto previews = L"LiquidTaskbar.Previews.05";
constexpr auto attached = L"LiquidTaskbar.Attached.05";
static HMODULE module;
BOOL WINAPI DllMain(HMODULE h, DWORD reason, LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH)
        module = h;
    return TRUE;
}
struct Surface
{
    weak_ref<Shape> shape;
    M::Brush original{nullptr};
    M::SolidColorBrush panel{nullptr};
    double opacity;
    bool border, preview;
    unsigned previous = 0, color = 0;
    Surface(Shape const &item, bool line, bool hover)
        : shape(item), original(item.Fill()), opacity(item.Opacity()), border(line), preview(hover)
    {
    }
    bool update()
    {
        auto item = shape.get();
        if (!item)
            return false;
        HWND task = FindWindowW(L"Shell_TrayWnd", nullptr);
        if (preview)
        {
            // Keep this independent of the active finish. A visible-window
            // override often restores Windows Default just as thumbnails appear.
            auto host = (HWND)GetPropW(task, previews);
            if (IsWindow(host) && GetPropW(host, L"LT.Previews"))
            {
                BYTE shade = item.ActualTheme() == X::ElementTheme::Light ? 245 : 35;
                if (!panel || panel.Color().R != shade)
                    panel = M::SolidColorBrush(Windows::UI::Color{255, shade, shade, shade});
                // Explorer can recycle the same popup and reassign its brush.
                if (item.Fill() != panel)
                    item.Fill(panel);
                if (item.Opacity() != 1.)
                    item.Opacity(1.);
            }
            else if (panel)
            {
                if (item.Fill() == panel)
                {
                    item.Fill(original);
                    item.Opacity(opacity);
                }
                panel = nullptr;
            }
            return true;
        }
        HWND owner = (HWND)GetPropW(task, control);
        unsigned flags = 0, tint = 0;
        if (IsWindow(owner))
        {
            flags = (unsigned)(UINT_PTR)GetPropW(owner, L"LT.Style");
            tint = (unsigned)(UINT_PTR)GetPropW(owner, L"LT.Color");
        }
        if (flags == previous && color == tint)
            return true;
        auto mode = flags & 255u;
        if (border)
            item.Opacity((flags & 256u) ? 0. : opacity);
        else if (mode == 0)
        {
            item.Fill(original);
            item.Opacity(opacity);
        }
        else if (mode == 1 || mode == 4 || mode == 5)
        {
            item.Opacity(0.);
        }
        else if (mode == 2 || mode == 3)
        {
            Windows::UI::Color c{(BYTE)(tint >> 24), (BYTE)(tint >> 16), (BYTE)(tint >> 8), (BYTE)tint};
            if (mode == 3)
            {
                M::AcrylicBrush a;
                a.BackgroundSource(M::AcrylicBackgroundSource::HostBackdrop);
                a.TintColor({255, c.R, c.G, c.B});
                a.TintOpacity(c.A / 255.);
                a.FallbackColor({255, c.R, c.G, c.B});
                item.Fill(a);
            }
            else
                item.Fill(M::SolidColorBrush(c));
            item.Opacity(1.);
        }
        previous = flags;
        color = tint;
        return true;
    }
};
struct Watcher : implements<Watcher, IVisualTreeServiceCallback2>
{
    com_ptr<IXamlDiagnostics> diagnostics;
    explicit Watcher(com_ptr<IXamlDiagnostics> d) : diagnostics(d)
    {
    }
    static bool isPreview(X::DependencyObject node)
    {
        for (int i = 0; i < 18 && node; ++i, node = M::VisualTreeHelper::GetParent(node))
        {
            if (auto el = node.try_as<X::FrameworkElement>())
            {
                auto name = el.Name();
                if (name == L"HoverFlyoutBackgroundControl" || name == L"HoverFlyoutBackground")
                    return true;
            }
            if (get_class_name(node) == L"Taskbar.TaskbarFrame")
                break;
        }
        return false;
    }
    static bool inFrame(X::DependencyObject node)
    {
        // FlyoutFrame also contains a TaskbarBackground with identical shape names.
        for (int i = 0; i < 24 && node; ++i, node = M::VisualTreeHelper::GetParent(node))
        {
            auto type = get_class_name(node);
            if (type == L"Taskbar.FlyoutFrame")
                return false;
            if (type == L"Taskbar.TaskbarFrame")
                return true;
        }
        return false;
    }
    static void watchWidgets(X::UIElement const &item)
    {
        static thread_local weak_ref<X::UIElement> current;
        if (current.get() == item || !inFrame(item))
            return;
        current = item;
        X::DispatcherTimer timer;
        timer.Interval(std::chrono::milliseconds(160));
        timer.Tick([weak = make_weak(item), hidden = false](auto const &sender, auto const &) mutable noexcept {
            try
            {
                auto button = weak.get();
                if (!button)
                {
                    sender.template as<X::DispatcherTimer>().Stop();
                    return;
                }
                auto owner = (HWND)GetPropW(FindWindowW(L"Shell_TrayWnd", nullptr), control);
                bool hide = IsWindow(owner) && ((UINT_PTR)GetPropW(owner, L"LT.Style") & 512u);
                if (hide && button.Visibility() == X::Visibility::Visible)
                {
                    button.Visibility(X::Visibility::Collapsed);
                    hidden = true;
                }
                else if (!hide && hidden)
                {
                    button.ClearValue(X::UIElement::VisibilityProperty());
                    hidden = false;
                }
            }
            catch (...)
            {
            }
        });
        timer.Start();
    }
    static void bind(Shape const &item)
    {
        auto name = item.Name();
        if (name != L"BackgroundFill" && name != L"BackgroundStroke")
            return;
        bool preview = isPreview(item);
        if (preview ? name != L"BackgroundFill" : !inFrame(item))
            return;
        static thread_local weak_ref<Shape> fill, stroke, flyout;
        auto &current = preview ? flyout : name == L"BackgroundFill" ? fill : stroke;
        if (current.get() == item)
            return;
        current = item;
        auto surface = std::make_shared<Surface>(item, name == L"BackgroundStroke", preview);
        X::DispatcherTimer timer;
        timer.Interval(std::chrono::milliseconds(125));
        timer.Tick([surface](auto const &sender, auto const &) noexcept {
            try
            {
                if (!surface->update())
                    sender.template as<X::DispatcherTimer>().Stop();
            }
            catch (...)
            {
            }
        });
        timer.Start();
        if (!surface->border && !preview)
            SetPropW(FindWindowW(L"Shell_TrayWnd", nullptr), attached, (HANDLE)1);
        surface->update();
    }
    static void visit(X::DependencyObject const &node, int depth)
    {
        if (!node || depth > 16)
            return;
        if (get_class_name(node) == L"Taskbar.AugmentedEntryPointButton")
            watchWidgets(node.as<X::UIElement>());
        if (auto item = node.try_as<Shape>())
            bind(item);
        auto count = M::VisualTreeHelper::GetChildrenCount(node);
        for (int i = 0; i < count; i++)
            visit(M::VisualTreeHelper::GetChild(node, i), depth + 1);
    }
    HRESULT STDMETHODCALLTYPE OnElementStateChanged(InstanceHandle, VisualElementState, LPCWSTR) noexcept override
    {
        return S_OK;
    }
    HRESULT STDMETHODCALLTYPE OnVisualTreeChange(ParentChildRelation, VisualElement element,
                                                 VisualMutationType mutation) noexcept override
    {
        if (mutation != Add)
            return S_OK;
        bool widget = element.Type && std::wstring_view(element.Type) == L"Taskbar.AugmentedEntryPointButton";
        if (!widget && GetPropW(FindWindowW(L"Shell_TrayWnd", nullptr), attached) &&
            (!element.Type || !std::wstring_view(element.Type).ends_with(L"Rectangle")))
            return S_OK;
        try
        {
            static thread_local bool scanned = false;
            bool rectangle = element.Type && std::wstring_view(element.Type).ends_with(L"Rectangle");
            if (scanned && !rectangle && !widget)
                return S_OK;
            Windows::Foundation::IInspectable instance{nullptr};
            check_hresult(diagnostics->GetIInspectableFromHandle(
                element.Handle, reinterpret_cast<::IInspectable **>(put_abi(instance))));
            if (widget)
                watchWidgets(instance.as<X::UIElement>());
            if (rectangle)
                if (auto shape = instance.try_as<Shape>())
                    bind(shape);
            if (!scanned)
            {
                auto view = instance.try_as<X::UIElement>();
                auto root = view ? view.XamlRoot() : nullptr;
                if (root && root.Content())
                {
                    auto content = root.Content();
                    auto type = get_class_name(content);
                    if (std::wstring_view(type).find(L"Taskbar") != std::wstring_view::npos ||
                        GetCurrentThreadId() ==
                            GetWindowThreadProcessId(FindWindowW(L"Shell_TrayWnd", nullptr), nullptr))
                    {
                        scanned = true;
                        visit(content, 0);
                    }
                }
            }
        }
        catch (...)
        {
        }
        return S_OK;
    }
};
struct Site : implements<Site, IObjectWithSite>
{
    com_ptr<IUnknown> site;
    static fire_and_forget subscribe(com_ptr<IUnknown> host)
    {
        try
        {
            co_await resume_background();
            auto service = host.as<IVisualTreeService>();
            auto watcher = make_self<Watcher>(host.as<IXamlDiagnostics>());
            check_hresult(service->AdviseVisualTreeChange(watcher.get()));
        }
        catch (...)
        {
        }
    }
    HRESULT STDMETHODCALLTYPE SetSite(IUnknown *value) noexcept override
    {
        try
        {
            site.copy_from(value);
            if (value)
                subscribe(site);
            return S_OK;
        }
        catch (...)
        {
            return to_hresult();
        }
    }
    HRESULT STDMETHODCALLTYPE GetSite(REFIID id, void **out) noexcept override
    {
        return site ? site->QueryInterface(id, out) : E_FAIL;
    }
};
struct Factory : implements<Factory, IClassFactory>
{
    HRESULT STDMETHODCALLTYPE CreateInstance(IUnknown *outer, REFIID id, void **out) noexcept override
    {
        if (outer)
            return CLASS_E_NOAGGREGATION;
        try
        {
            return make_self<Site>()->QueryInterface(id, out);
        }
        catch (...)
        {
            return to_hresult();
        }
    }
    HRESULT STDMETHODCALLTYPE LockServer(BOOL) noexcept override
    {
        return S_OK;
    }
};
STDAPI DllGetClassObject(REFCLSID cls, REFIID id, void **out)
{
    if (cls != extension)
        return CLASS_E_CLASSNOTAVAILABLE;
    try
    {
        return make_self<Factory>()->QueryInterface(id, out);
    }
    catch (...)
    {
        return to_hresult();
    }
}
STDAPI DllCanUnloadNow()
{
    return get_module_lock() ? S_FALSE : S_OK;
}
extern "C" __declspec(dllexport) HRESULT ConnectTaskbar() noexcept
{
    HWND task = FindWindowW(L"Shell_TrayWnd", nullptr);
    DWORD pid = 0;
    GetWindowThreadProcessId(task, &pid);
    if (!pid || GetShellWindow() == nullptr)
        return E_PENDING;
    DWORD desktop = 0;
    GetWindowThreadProcessId(GetShellWindow(), &desktop);
    if (pid != desktop)
        return E_ACCESSDENIED;
    if (GetPropW(task, attached))
        return S_OK;
    wchar_t path[MAX_PATH]{};
    if (GetModuleFileNameW(module, path, MAX_PATH) >= MAX_PATH)
        return E_FAIL;
    static auto xaml = LoadLibraryExW(L"Windows.UI.Xaml.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32);
    if (!xaml)
        return HRESULT_FROM_WIN32(GetLastError());
    auto init =
        reinterpret_cast<decltype(&InitializeXamlDiagnosticsEx)>(GetProcAddress(xaml, "InitializeXamlDiagnosticsEx"));
    if (!init)
        return E_NOTIMPL;
    HRESULT result = E_FAIL;
    for (int i = 1; i <= 16; i++)
    {
        wchar_t endpoint[64];
        swprintf_s(endpoint, L"VisualDiagConnection%d", i);
        result = init(endpoint, pid, L"", path, extension, nullptr);
        if (result != HRESULT_FROM_WIN32(ERROR_NOT_FOUND))
            break;
    }
    return result;
}
