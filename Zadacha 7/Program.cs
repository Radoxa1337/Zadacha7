using System;
using System.IO;
using System.Collections.Generic;

public class Request : IComparable<Request>
{
    public int Priority { get; set; }
    public int RequestNumber { get; set; }
    public int StepAdded { get; set; }
    public int StepRemoved { get; set; }

    public Request(int priority, int requestNumber, int stepAdded)
    {
        Priority = priority;
        RequestNumber = requestNumber;
        StepAdded = stepAdded;
        StepRemoved = -1; 
    }

    public int CompareTo(Request other)
    {
        return other.Priority.CompareTo(this.Priority);
    }

    public int GetWaitingTime()
    {
        if (StepRemoved == -1) return 0;
        return StepRemoved - StepAdded;
    }

    public override string ToString()
    {
        return $"Заявка №{RequestNumber} (Приоритет: {Priority}, Добавлена на шаге: {StepAdded}, Удалена на шаге: {(StepRemoved == -1 ? "не удалена" : StepRemoved.ToString())})";
    }
}

public class RequestComparer : PriorityQueueComparer<Request>
{
    public int Compare(Request x, Request y)
    {
        return y.Priority.CompareTo(x.Priority);
    }
}

class Program
{
    private static StreamWriter logFile;
    private static int requestCounter = 0;
    private static Request longestWaitingRequest = null;
    private static int maxWaitingTime = 0;

    static void Main(string[] args)
    {
        Console.Write("Введите количество шагов добавления заявок (N): ");
        int N = int.Parse(Console.ReadLine());

        logFile = new StreamWriter("log.txt");

        var queue = new MyPriorityQueue<Request>(new RequestComparer());

        Random random = new Random();

        try
        {
            for (int step = 1; step <= N; step++)
            {
                Console.WriteLine($"\n=== Шаг {step} ===");

                int requestsToAdd = random.Next(1, 11);
                Console.WriteLine($"Добавляется заявок: {requestsToAdd}");

                for (int i = 0; i < requestsToAdd; i++)
                {
                    requestCounter++;
                    int priority = random.Next(1, 6);
                    var request = new Request(priority, requestCounter, step);
                    queue.Add(request);

                    LogAction("ADD", request, step);
                    Console.WriteLine($"  Добавлена: {request}");
                }

                if (!queue.IsEmpty())
                {
                    var removedRequest = queue.Poll();
                    removedRequest.StepRemoved = step;

                    LogAction("REMOVE", removedRequest, step);
                    Console.WriteLine($"  Удалена: {removedRequest}");

                    int waitingTime = removedRequest.GetWaitingTime();
                    if (waitingTime > maxWaitingTime)
                    {
                        maxWaitingTime = waitingTime;
                        longestWaitingRequest = removedRequest;
                    }
                }
                else
                {
                    Console.WriteLine("  Очередь пуста, нечего удалять");
                }

                Console.WriteLine($"Текущий размер очереди: {queue.Size()}");
            }

            int removalStep = N + 1;
            while (!queue.IsEmpty())
            {
                Console.WriteLine($"\n=== Шаг {removalStep} (только удаление) ===");

                var removedRequest = queue.Poll();
                removedRequest.StepRemoved = removalStep;

                LogAction("REMOVE", removedRequest, removalStep);
                Console.WriteLine($"  Удалена: {removedRequest}");

                int waitingTime = removedRequest.GetWaitingTime();
                if (waitingTime > maxWaitingTime)
                {
                    maxWaitingTime = waitingTime;
                    longestWaitingRequest = removedRequest;
                }

                Console.WriteLine($"Текущий размер очереди: {queue.Size()}");
                removalStep++;
            }

            Console.WriteLine("\n=== РЕЗУЛЬТАТЫ ===");
            if (longestWaitingRequest != null)
            {
                Console.WriteLine($"Максимальное время ожидания: {maxWaitingTime} шагов");
                Console.WriteLine($"Заявка с максимальным временем ожидания:");
                Console.WriteLine($"  {longestWaitingRequest}");
                Console.WriteLine($"  Время ожидания: {maxWaitingTime} шагов");
            }
            else
            {
                Console.WriteLine("Не было обработано ни одной заявки");
            }

            Console.WriteLine($"Всего обработано заявок: {requestCounter}");
        }
        finally
        {
            logFile.Close();
            Console.WriteLine("\nЛог записан в файл log.txt");
        }
    }

    private static void LogAction(string action, Request request, int step)
    {
        string logEntry = $"{action} {request.RequestNumber} {request.Priority} {step}";
        logFile.WriteLine(logEntry);
    }
}

public interface PriorityQueueComparer<T>
{
    int Compare(T x, T y);
}

public class MyPriorityQueue<T> where T : IComparable<T>
{
    private T[] queue;
    private int size;
    private PriorityQueueComparer<T> comparator;

    private const int DEFAULT_INITIAL_CAPACITY = 11;

    public MyPriorityQueue(PriorityQueueComparer<T> comparer = null)
    {
        queue = new T[DEFAULT_INITIAL_CAPACITY];
        size = 0;
        comparator = comparer ?? new DefaultComparer<T>();
    }

    public MyPriorityQueue(T[] array, PriorityQueueComparer<T> comparer = null)
    {
        if (array == null)
            throw new ArgumentNullException(nameof(array));

        queue = new T[Math.Max(array.Length, DEFAULT_INITIAL_CAPACITY)];
        Array.Copy(array, queue, array.Length);
        size = array.Length;
        comparator = comparer ?? new DefaultComparer<T>();

        BuildMaxHeap();
    }

    public void Add(T element)
    {
        if (element == null)
            throw new ArgumentNullException(nameof(element));

        EnsureCapacity();
        queue[size] = element;
        size++;
        ShiftUp(size - 1);
    }

    public T Poll()
    {
        if (size == 0)
            return default(T);

        T result = queue[0];
        RemoveAt(0);
        return result;
    }

    public bool IsEmpty() => size == 0;
    public int Size() => size;

    public T Peek()
    {
        if (size == 0)
            return default(T);
        return queue[0];
    }

    public void Clear()
    {
        Array.Clear(queue, 0, size);
        size = 0;
    }

    public bool Contains(T element)
    {
        if (element == null) return false;

        for (int i = 0; i < size; i++)
        {
            if (EqualityComparer<T>.Default.Equals(queue[i], element))
                return true;
        }
        return false;
    }

    public T[] ToArray()
    {
        var result = new T[size];
        Array.Copy(queue, result, size);
        return result;
    }

    private void BuildMaxHeap()
    {
        for (int i = (size - 1) / 2; i >= 0; i--)
        {
            ShiftDown(i);
        }
    }

    private void ShiftUp(int index)
    {
        while (index > 0)
        {
            int parent = (index - 1) / 2;
            if (comparator.Compare(queue[index], queue[parent]) <= 0)
                break;

            Swap(index, parent);
            index = parent;
        }
    }

    private void ShiftDown(int index)
    {
        while (index * 2 + 1 < size)
        {
            int leftChild = 2 * index + 1;
            int rightChild = 2 * index + 2;
            int largest = index;

            if (leftChild < size && comparator.Compare(queue[leftChild], queue[largest]) > 0)
                largest = leftChild;

            if (rightChild < size && comparator.Compare(queue[rightChild], queue[largest]) > 0)
                largest = rightChild;

            if (largest == index)
                break;

            Swap(index, largest);
            index = largest;
        }
    }

    private void RemoveAt(int index)
    {
        queue[index] = queue[size - 1];
        size--;

        if (index < size)
        {
            if (index > 0 && comparator.Compare(queue[index], queue[(index - 1) / 2]) > 0)
            {
                ShiftUp(index);
            }
            else
            {
                ShiftDown(index);
            }
        }
    }

    private void EnsureCapacity()
    {
        if (size < queue.Length)
            return;

        int newCapacity;
        if (queue.Length < 64)
        {
            newCapacity = queue.Length + 2;
        }
        else
        {
            newCapacity = queue.Length + (queue.Length / 2);
        }

        Array.Resize(ref queue, newCapacity);
    }

    private void Swap(int i, int j)
    {
        T temp = queue[i];
        queue[i] = queue[j];
        queue[j] = temp;
    }
}

public class DefaultComparer<T> : PriorityQueueComparer<T> where T : IComparable<T>
{
    public int Compare(T x, T y) => x.CompareTo(y);
}