using System;
using System.Collections.Generic;
using System.Linq;

namespace CompositeStudyCourses;

// Общий интерфейс для всех элементов учебной системы:
// и для отдельных объектов, и для составных контейнеров.
public interface IStudyItem
{
    string Title { get; }
    int DurationMinutes { get; }
    int TaskCount { get; }
    int Points { get; }
    int StepCount { get; }
    int CompletedStepCount { get; }
    double CompletionPercent { get; }
    void Display(int indent = 0);
    void WriteTo(TextWriter writer, int indent = 0);
    string? FindPath(string title);
}

// Базовый класс для листьев дерева.
// Листья не содержат вложенных элементов, а только свои собственные данные.
public abstract class StudyLeaf : IStudyItem
{
    protected StudyLeaf(string title, int durationMinutes, int taskCount, int points, bool isCompleted)
    {
        Title = title;
        DurationMinutes = durationMinutes;
        TaskCount = taskCount;
        Points = points;
        IsCompleted = isCompleted;
    }

    public string Title { get; }
    public int DurationMinutes { get; }
    public int TaskCount { get; }
    public int Points { get; }
    public bool IsCompleted { get; }
    public int StepCount => 1;
    public int CompletedStepCount => IsCompleted ? 1 : 0;
    public double CompletionPercent => IsCompleted ? 100 : 0;

    protected abstract string ItemType { get; }

    // Вывод информации об отдельном элементе с учётом отступа в дереве.
    public void Display(int indent = 0)
    {
        WriteTo(Console.Out, indent);
    }

    // Один и тот же элемент можно выводить и в консоль, и в текстовый файл.
    public void WriteTo(TextWriter writer, int indent = 0)
    {
        string padding = new(' ', indent);
        string status = IsCompleted ? "завершён" : "в процессе";
        writer.WriteLine(
            $"{padding}- {ItemType}: {Title} ({DurationMinutes} мин., заданий: {TaskCount}, баллов: {Points}, статус: {status})");
    }

    // Лист либо сам совпадает с искомым названием, либо нет.
    public string? FindPath(string title)
    {
        return Title.Equals(title, StringComparison.OrdinalIgnoreCase)
            ? Title
            : null;
    }
}

// Урок — простой элемент структуры.
// Он имеет длительность, но не считается заданием.
public sealed class Lesson : StudyLeaf
{
    public Lesson(string title, int durationMinutes, bool isCompleted)
        : base(title, durationMinutes, taskCount: 0, points: 0, isCompleted)
    {
    }

    protected override string ItemType => "Урок";
}

// Тест — простой элемент структуры.
// Считается одним заданием.
public sealed class Quiz : StudyLeaf
{
    public Quiz(string title, int durationMinutes, int points, bool isCompleted)
        : base(title, durationMinutes, taskCount: 1, points, isCompleted)
    {
    }

    protected override string ItemType => "Тест";
}

// Практическое задание — простой элемент структуры.
// Также считается одним заданием.
public sealed class PracticeTask : StudyLeaf
{
    public PracticeTask(string title, int durationMinutes, int points, bool isCompleted)
        : base(title, durationMinutes, taskCount: 1, points, isCompleted)
    {
    }

    protected override string ItemType => "Практика";
}

// Базовый класс для составных объектов Composite.
// Он хранит дочерние элементы и умеет работать с ними как с единым целым.
public abstract class StudyComposite : IStudyItem
{
    private readonly List<IStudyItem> _items = [];

    protected StudyComposite(string title)
    {
        Title = title;
    }

    public string Title { get; }
    public int DurationMinutes => _items.Sum(item => item.DurationMinutes);
    public int TaskCount => _items.Sum(item => item.TaskCount);
    public int Points => _items.Sum(item => item.Points);
    public int StepCount => _items.Sum(item => item.StepCount);
    public int CompletedStepCount => _items.Sum(item => item.CompletedStepCount);
    public double CompletionPercent => StepCount == 0 ? 0 : (double)CompletedStepCount / StepCount * 100;
    public IReadOnlyList<IStudyItem> Items => _items;

    protected abstract string ItemType { get; }

    // Добавление дочернего элемента в составной объект.
    public void Add(IStudyItem item)
    {
        _items.Add(item);
    }

    // Вывод контейнера и рекурсивный вывод всех вложенных элементов.
    public void Display(int indent = 0)
    {
        WriteTo(Console.Out, indent);
    }

    // Составной объект записывает себя и затем рекурсивно записывает всех потомков.
    public void WriteTo(TextWriter writer, int indent = 0)
    {
        string padding = new(' ', indent);
        writer.WriteLine(
            $"{padding}+ {ItemType}: {Title} ({DurationMinutes} мин., заданий: {TaskCount}, баллов: {Points}, прогресс: {CompletionPercent:F0}%)");

        foreach (IStudyItem item in _items)
        {
            item.WriteTo(writer, indent + 4);
        }
    }

    // Поиск пути до элемента выполняется рекурсивно по всему дереву.
    public string? FindPath(string title)
    {
        if (Title.Equals(title, StringComparison.OrdinalIgnoreCase))
        {
            return Title;
        }

        foreach (IStudyItem item in _items)
        {
            string? childPath = item.FindPath(title);

            if (childPath is not null)
            {
                return $"{Title} -> {childPath}";
            }
        }

        return null;
    }
}

// Модуль — составной объект, который объединяет уроки, тесты и практику.
public sealed class Module : StudyComposite
{
    public Module(string title)
        : base(title)
    {
    }

    protected override string ItemType => "Модуль";
}

// Курс — верхний составной объект, состоящий из модулей и других учебных элементов.
public sealed class Course : StudyComposite
{
    public Course(string title)
        : base(title)
    {
    }

    protected override string ItemType => "Курс";
}

// Точка входа в программу.
// Здесь создаётся учебный курс и демонстрируется работа паттерна Composite.
public static class Program
{
    public static void Main()
    {
        Course course = BuildCourse();

        PrintCourseReport(course);
    }

    // Метод создаёт пример дерева:
    // курс содержит модули, а модули содержат уроки, тесты и практические задания.
    private static Course BuildCourse()
    {
        Course course = new("C# Developer Start");

        // Первый модуль курса.
        Module basicsModule = new("Основы C#");
        basicsModule.Add(new Lesson("Введение в платформу .NET", 25, isCompleted: true));
        basicsModule.Add(new Lesson("Переменные, типы данных и операторы", 40, isCompleted: true));
        basicsModule.Add(new Quiz("Проверка знаний по базовому синтаксису", 15, 10, isCompleted: true));

        // Второй модуль курса.
        Module oopModule = new("ООП и паттерны");
        oopModule.Add(new Lesson("Классы, объекты и инкапсуляция", 35, isCompleted: true));
        oopModule.Add(new Lesson("Наследование и полиморфизм", 30, isCompleted: false));
        oopModule.Add(new PracticeTask("Создать иерархию фигур", 50, 20, isCompleted: false));

        // Третий модуль курса, посвящённый самому паттерну Composite.
        Module compositeModule = new("Паттерн Composite");
        compositeModule.Add(new Lesson("Идея паттерна Composite", 20, isCompleted: true));
        compositeModule.Add(new Lesson("Единый интерфейс для объектов и групп", 25, isCompleted: false));
        compositeModule.Add(new Quiz("Тест по паттерну Composite", 10, 15, isCompleted: false));
        compositeModule.Add(new PracticeTask("Собрать дерево учебного курса", 45, 25, isCompleted: false));

        // Добавление всех модулей в общий курс.
        course.Add(basicsModule);
        course.Add(oopModule);
        course.Add(compositeModule);

        return course;
    }

    // Отдельный метод убирает лишние детали из Main
    // и собирает весь вывод программы в одном месте.
    private static void PrintCourseReport(Course course)
    {
        string reportPath = SaveCourseReport(course);

        Console.WriteLine("Паттерн Composite");
        Console.WriteLine("Тема: Система учебных курсов и модулей");
        Console.WriteLine();

        Console.WriteLine("Структура курса:");
        course.Display();

        Console.WriteLine();
        Console.WriteLine("Итоговая статистика:");
        Console.WriteLine($"Общая длительность обучения: {course.DurationMinutes} мин.");
        Console.WriteLine($"Количество всех заданий: {course.TaskCount}");
        Console.WriteLine($"Суммарное количество баллов: {course.Points}");
        Console.WriteLine($"Пройдено шагов: {course.CompletedStepCount} из {course.StepCount}");
        Console.WriteLine($"Общий прогресс курса: {course.CompletionPercent:F0}%");

        Console.WriteLine();
        Console.WriteLine("Пример поиска по дереву:");
        Console.WriteLine(course.FindPath("Тест по паттерну Composite") ?? "Элемент не найден");

        Console.WriteLine();
        Console.WriteLine($"Отчёт также сохранён в файл: {reportPath}");
    }

    // Сохранение структуры курса в текстовый файл показывает,
    // что с Composite можно работать не только в консоли.
    private static string SaveCourseReport(Course course)
    {
        string reportPath = Path.Combine(Environment.CurrentDirectory, "course-report.txt");

        using StreamWriter writer = new(reportPath, append: false);
        writer.WriteLine("Отчёт по учебному курсу");
        writer.WriteLine();
        course.WriteTo(writer);

        return reportPath;
    }
}
