using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SortingComparison;

public partial class MainViewModel : ObservableObject
{
    private const string RunningText = "Сортируется...";

    private readonly ArraySorter _sorter;
    private readonly SynchronizationContext _uiContext;
    private int[] _originalArray;
    private int _runningCount;   // сколько сортировок сейчас выполняется (меняется только в UI-потоке)

    // Наблюдаемые свойства 
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenerateArrayCommand))]
    private int _arraySize = 1000;

    [ObservableProperty]
    private string _originalArrayString;

    [ObservableProperty]
    private string _bubbleSortResult;

    [ObservableProperty]
    private string _quickSortResult;

    [ObservableProperty]
    private string _insertionSortResult;

    [ObservableProperty]
    private string _totalComparisons = "Общее число сравнений: 0";

    public MainViewModel()
    {
        _sorter = new ArraySorter();
        // Контекст синхронизации UI-потока (ViewModel создаётся в конструкторе окна, т.е. в UI-потоке)
        _uiContext = SynchronizationContext.Current ?? new SynchronizationContext();

        _sorter.BubbleSortCompleted += OnBubbleSortCompleted;
        _sorter.QuickSortCompleted += OnQuickSortCompleted;
        _sorter.InsertionSortCompleted += OnInsertionSortCompleted;
    }

    // Генерация массива
    private bool CanGenerateArray() => _runningCount == 0 && ArraySize > 0;

    [RelayCommand(CanExecute = nameof(CanGenerateArray))]
    private void GenerateArray()
    {
        _originalArray = _sorter.GenerateRandomArray(ArraySize);
        _sorter.ResetTotal();

        OriginalArrayString = "Исходный массив: " + string.Join(", ", _originalArray.Take(20))
                              + (_originalArray.Length > 20 ? "..." : "");

        BubbleSortResult = QuickSortResult = InsertionSortResult = null;
        TotalComparisons = "Общее число сравнений: 0";

        NotifyAllCommands();
    }

    // Пузырьковая
    private bool CanSortBubble() => _originalArray != null && BubbleSortResult != RunningText;

    [RelayCommand(CanExecute = nameof(CanSortBubble))]
    private void BubbleSort()
    {
        var data = _originalArray;           // фиксируем ссылку на массив
        BubbleSortResult = RunningText;
        _runningCount++;
        NotifyAllCommands();

        var thread = new Thread(() => _sorter.BubbleSort(data)) { IsBackground = true };
        thread.Start();
    }

    // Быстрая
    private bool CanSortQuick() => _originalArray != null && QuickSortResult != RunningText;

    [RelayCommand(CanExecute = nameof(CanSortQuick))]
    private void QuickSort()
    {
        var data = _originalArray;
        QuickSortResult = RunningText;
        _runningCount++;
        NotifyAllCommands();

        var thread = new Thread(() => _sorter.QuickSort(data)) { IsBackground = true };
        thread.Start();
    }

    // Вставками
    private bool CanSortInsertion() => _originalArray != null && InsertionSortResult != RunningText;

    [RelayCommand(CanExecute = nameof(CanSortInsertion))]
    private void InsertionSort()
    {
        var data = _originalArray;
        InsertionSortResult = RunningText;
        _runningCount++;
        NotifyAllCommands();

        var thread = new Thread(() => _sorter.InsertionSort(data)) { IsBackground = true };
        thread.Start();
    }

    // Обработчики событий (вызываются из фоновых потоков)
    private void OnBubbleSortCompleted(int[] sortedArray, long comparisons, double elapsedMs)
    {
        _uiContext.Post(_ =>
        {
            BubbleSortResult = $"Пузырьковая: {FormatArray(sortedArray)}, время: {elapsedMs:F2} мс, сравнений: {comparisons}";
            FinishSort();
        }, null);
    }

    private void OnQuickSortCompleted(int[] sortedArray, long comparisons, double elapsedMs)
    {
        _uiContext.Post(_ =>
        {
            QuickSortResult = $"Быстрая: {FormatArray(sortedArray)}, время: {elapsedMs:F2} мс, сравнений: {comparisons}";
            FinishSort();
        }, null);
    }

    private void OnInsertionSortCompleted(int[] sortedArray, long comparisons, double elapsedMs)
    {
        _uiContext.Post(_ =>
        {
            InsertionSortResult = $"Вставками: {FormatArray(sortedArray)}, время: {elapsedMs:F2} мс, сравнений: {comparisons}";
            FinishSort();
        }, null);
    }

    // Выполняется в UI-потоке
    private void FinishSort()
    {
        _runningCount--;
        TotalComparisons = $"Общее число сравнений: {_sorter.TotalComparisons}";
        NotifyAllCommands();
    }

    private void NotifyAllCommands()
    {
        GenerateArrayCommand.NotifyCanExecuteChanged();
        BubbleSortCommand.NotifyCanExecuteChanged();
        QuickSortCommand.NotifyCanExecuteChanged();
        InsertionSortCommand.NotifyCanExecuteChanged();
    }

    private static string FormatArray(int[] arr)
    {
        if (arr.Length <= 10)
            return string.Join(", ", arr);
        return string.Join(", ", arr.Take(5)) + "...";
    }
}
