using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

// 1. Существующие интерфейсы (из предыдущих частей)
public interface IButton { void Draw(); }
public interface IThemeFactory { IButton CreateButton(); }
public class FluentTheme : IThemeFactory
{
    public IButton CreateButton() => new FluentButton();
    public override string ToString() => "FluentTheme";
}
public class FluentButton : IButton
{
    public void Draw() => Console.WriteLine("Нарисована кнопка Fluent");
}

public interface IWidget { void Render(); }
public abstract class WidgetFactory
{
    public abstract IWidget CreateWidget(string type);
}
public class SimpleWidgetFactory : WidgetFactory
{
    public override IWidget CreateWidget(string type) => new SimpleWidget(type);
}
public class SimpleWidget : IWidget
{
    string _name;
    public SimpleWidget(string name) { _name = name; }
    public void Render() => Console.WriteLine($"Виджет: {_name}");
}

// 2. Целевой интерфейс для адаптера
public interface IDialogRenderer
{
    void RenderWindow(string title);
    void RenderButton(int x, int y, string text);
}
public interface IFontEngine
{
    void RenderText(string text, int x, int y);
}

//3. Legacy движок (адаптируемый)
public class LegacyGraphicsEngine
{
    public void InitializeRawContext(IntPtr handle) { }
    public void DrawNativeButton(int x, int y, int w, int h, string label)
        => Console.WriteLine($"Legacy: кнопка [{label}] в ({x},{y})");
    public void RenderTextRaster(string font, int size, int r, int g, int b, int x, int y, string text)
        => Console.WriteLine($"Legacy: текст '{text}' шрифтом {font} в ({x},{y})");
    public void ShowModalWindow(IntPtr parent, string title, bool block) { }
}

// 4. Объектный адаптер (композиция)
public class LegacyDialogRendererAdapter : IDialogRenderer
{
    private readonly LegacyGraphicsEngine _legacy;
    public LegacyDialogRendererAdapter(LegacyGraphicsEngine legacy) => _legacy = legacy;

    public void RenderWindow(string title)
    {
        _legacy.ShowModalWindow(IntPtr.Zero, title, true);
        _legacy.RenderTextRaster("Arial", 14, 0, 0, 0, 10, 10, title);
    }

    public void RenderButton(int x, int y, string text)
    {
        _legacy.DrawNativeButton(x, y, 100, 30, text);
    }
}

// Фабричный метод для создания адаптера (интеграция с Factory Method)
public class AdapterWidgetFactory : WidgetFactory
{
    public override IWidget CreateWidget(string type)
    {
        if (type == "LegacyRenderer")
            return new LegacyRendererWidget();
        return new SimpleWidget(type);
    }
}

public class LegacyRendererWidget : IWidget
{
    public void Render()
    {
        var adapter = new LegacyDialogRendererAdapter(new LegacyGraphicsEngine());
        adapter.RenderWindow("Окно через адаптер");
        adapter.RenderButton(20, 50, "OK");
    }
}

// 5. Singleton для телеметрии
public interface IApplicationTelemetry
{
    void LogOperation(string category, string action, double ms);
    IReadOnlyDictionary<string, int> GetCounters();
    void Reset();
}

public sealed class ApplicationTelemetry : IApplicationTelemetry
{
    private static readonly Lazy<ApplicationTelemetry> _instance =
        new Lazy<ApplicationTelemetry>(() => new ApplicationTelemetry());
    public static ApplicationTelemetry Instance => _instance.Value;

    private readonly ConcurrentDictionary<string, int> _counters = new();

    private ApplicationTelemetry() { }

    public void LogOperation(string category, string action, double ms)
    {
        string key = $"{category}:{action}";
        _counters.AddOrUpdate(key, 1, (k, v) => v + 1);
        Console.WriteLine($"[Telemetry] {category}.{action} за {ms:F2} мс");
    }

    public IReadOnlyDictionary<string, int> GetCounters() => _counters;
    public void Reset() => _counters.Clear();
}

//6. Интеграция: Builder с логированием
public class Dialog
{
    public string Title { get; set; } = "";
    public List<string> Buttons { get; set; } = new();
    public IThemeFactory? Theme { get; set; }
    public IWidget? CustomWidget { get; set; }
    public void Show() => Console.WriteLine($"Диалог: {Title}");
}

public interface IDialogBuilder
{
    IDialogBuilder SetTitle(string title);
    IDialogBuilder AddButton(string text);
    IDialogBuilder SetTheme(IThemeFactory theme);
    IDialogBuilder AddCustomWidget(IWidget widget);
    Dialog Build();
}

public class DialogBuilder : IDialogBuilder
{
    private Dialog _dialog = new();
    public IDialogBuilder SetTitle(string title) { _dialog.Title = title; return this; }
    public IDialogBuilder AddButton(string text) { _dialog.Buttons.Add(text); return this; }
    public IDialogBuilder SetTheme(IThemeFactory theme) { _dialog.Theme = theme; return this; }
    public IDialogBuilder AddCustomWidget(IWidget widget) { _dialog.CustomWidget = widget; return this; }

    public Dialog Build()
    {
        if (string.IsNullOrEmpty(_dialog.Title)) throw new Exception("Заголовок обязателен");
        if (_dialog.Buttons.Count == 0) throw new Exception("Нужна кнопка");
        if (_dialog.Theme == null) throw new Exception("Тема обязательна");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = _dialog;
        sw.Stop();
        ApplicationTelemetry.Instance.LogOperation("Builder", "Build", sw.Elapsed.TotalMilliseconds);
        return result;
    }
}

// 7. Director
public static class DialogDirector
{
    public static Dialog CreateErrorDialog(IThemeFactory theme, IWidget? widget = null)
    {
        var builder = new DialogBuilder();
        builder.SetTitle("Ошибка").AddButton("OK").SetTheme(theme);
        if (widget != null) builder.AddCustomWidget(widget);
        return builder.Build();
    }
}

// 8. Простой клон (Prototype) без глубокой логики
public static class DialogCloner
{
    public static Dialog ShallowClone(Dialog original)
    {
        var clone = new Dialog
        {
            Title = original.Title,
            Buttons = new List<string>(original.Buttons),
            Theme = original.Theme,
            CustomWidget = original.CustomWidget
        };
        return clone;
    }
}

// 9. End-to-End сценарий
public static class EndToEndRunner
{
    public static void Run()
    {
        Console.WriteLine("=== End-to-End Demo ===\n");

        // Инициализация
        IThemeFactory theme = new FluentTheme();
        WidgetFactory widgetFactory = new AdapterWidgetFactory(); // через адаптер

        // Создание диалога через Builder + Director
        var originalDialog = DialogDirector.CreateErrorDialog(theme);
        Console.WriteLine("Оригинальный диалог создан через Builder (лог записан)");

        // Клонирование
        var clonedDialog = DialogCloner.ShallowClone(originalDialog);
        clonedDialog.Title = "Клон ошибки";
        Console.WriteLine("Клон создан без вызова Builder");

        // Создание диалога с адаптером через Factory Method
        var legacyWidget = widgetFactory.CreateWidget("LegacyRenderer");
        var dialogWithAdapter = DialogDirector.CreateErrorDialog(theme, legacyWidget);

        Console.WriteLine("\n=== Статистика Singleton ===");
        foreach (var kv in ApplicationTelemetry.Instance.GetCounters())
            Console.WriteLine($"{kv.Key}: {kv.Value}");

        // Сброс для тестов
        ApplicationTelemetry.Instance.Reset();
        Console.WriteLine("\nТелеметрия сброшена.");
    }
}

// Точка входа
class Program
{
    static void Main()
    {
        EndToEndRunner.Run();
    }
}